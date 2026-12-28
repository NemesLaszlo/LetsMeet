using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Saving;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Email.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Activities.Services;

internal sealed class ActivityService(IActivitiesDbContext db, IActivityVisibility visibility, IActivityRemoval removal, IAccountQuery accounts,
    AttendeeMails mails, IOptionsMonitor<ActivitySettings> settings, TimeProvider time) : IActivityService
{
    private static readonly TimeSpan day = TimeSpan.FromDays(1);

    private DateTime now => time.GetUtcNow().UtcDateTime;

    public async Task<Guid> CreateAsync(Guid hostId, SaveActivityDTO input, CancellationToken cancelToken)
    {
        var startsAt = startOf(input);
        var createdAt = now;
        await checkLimitAsync(hostId, createdAt, cancelToken);

        var activity = new Activity
        {
            HostId = hostId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            Category = input.Category,
            City = input.City.Trim(),
            Venue = input.Venue.Trim(),
            StartsAt = startsAt,
            TimeZone = input.TimeZone,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
        db.Activities.Add(activity);
        db.Attendances.Add(new Attendance { ActivityId = activity.Id, MemberId = hostId, CreatedAt = createdAt });
        await accounts.SaveForAsync(hostId, () => db.SaveDespiteDeadlocksAsync(cancelToken), cancelToken);

        return activity.Id;
    }

    public async Task UpdateAsync(Guid id, Guid memberId, SaveActivityDTO input, CancellationToken cancelToken)
    {
        await using var transaction = await db.BeginAsync(cancelToken);
        var before = await lockOwnAsync(id, memberId, cancelToken);
        if (before.CanceledAt != null)
            throw Errors.ActivityCanceled();

        var after = new Activity
        {
            Id = id,
            HostId = memberId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            Category = input.Category,
            City = input.City.Trim(),
            Venue = input.Venue.Trim(),
            StartsAt = startOf(input),
            TimeZone = input.TimeZone,
            CreatedAt = before.CreatedAt,
            UpdatedAt = now
        };
        await db.Activities.Where(a => a.Id == id).ExecuteUpdateAsync(a => a
            .SetProperty(x => x.Title, after.Title)
            .SetProperty(x => x.Description, after.Description)
            .SetProperty(x => x.Category, after.Category)
            .SetProperty(x => x.City, after.City)
            .SetProperty(x => x.Venue, after.Venue)
            .SetProperty(x => x.StartsAt, after.StartsAt)
            .SetProperty(x => x.TimeZone, after.TimeZone)
            .SetProperty(x => x.UpdatedAt, after.UpdatedAt), cancelToken);

        // The others have to know about another time or place, and about nothing else.
        if ((before.StartsAt, before.TimeZone, before.City, before.Venue) != (after.StartsAt, after.TimeZone, after.City, after.Venue))
            await mails.WriteRoundAsync(after, OutgoingMailKind.Changed, memberId, cancelToken);

        await transaction.CommitAsync(cancelToken);
    }

    public async Task SetCanceledAsync(Guid id, Guid memberId, bool canceled, CancellationToken cancelToken)
    {
        await using var transaction = await db.BeginAsync(cancelToken);
        var activity = await lockOwnAsync(id, memberId, cancelToken);
        var isCanceled = activity.CanceledAt != null;
        if (isCanceled == canceled)
            return;

        var changedAt = now;
        await db.Activities.Where(a => a.Id == id).ExecuteUpdateAsync(a => a
            .SetProperty(x => x.CanceledAt, canceled ? changedAt : null)
            .SetProperty(x => x.UpdatedAt, changedAt), cancelToken);

        var kind = canceled ? OutgoingMailKind.Canceled : OutgoingMailKind.Reactivated;
        await mails.WriteRoundAsync(activity, kind, memberId, cancelToken);

        await transaction.CommitAsync(cancelToken);
    }

    public async Task DeleteAsync(Guid id, Guid memberId, bool isModerator, CancellationToken cancelToken)
    {
        // The host never changes, so this needs no lock.
        var activity = await findAsync(id, cancelToken);
        if (activity.HostId != memberId && !isModerator)
            throw Errors.NotHost();

        var isRemoved = await removal.RemoveAsync(id, memberId, cancelToken);
        if (!isRemoved)
            throw Errors.ActivityNotFound();
    }

    private async Task checkLimitAsync(Guid hostId, DateTime createdAt, CancellationToken cancelToken)
    {
        var wait = await db.Activities.Where(a => a.HostId == hostId)
            .Select(a => a.CreatedAt)
            .FindWaitAsync(settings.CurrentValue.MaxPerDay, day, createdAt, cancelToken);
        if (wait != null)
            throw Errors.TooManyActivities(wait.Value);
    }

    private async Task<Activity> findAsync(Guid id, CancellationToken cancelToken) =>
        await visibility.VisibleActivities.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancelToken) ?? throw Errors.ActivityNotFound();

    /// <summary>Holds an activity that the member can still change: the host's own, before it starts.</summary>
    private async Task<Activity> lockOwnAsync(Guid id, Guid memberId, CancellationToken cancelToken)
    {
        await db.LockActivityAsync(id, cancelToken);

        var activity = await findAsync(id, cancelToken);
        if (activity.HostId != memberId)
            throw Errors.NotHost();
        if (activity.StartsAt <= now)
            throw Errors.ActivityStarted();

        return activity;
    }

    private DateTime startOf(SaveActivityDTO input)
    {
        var startsAt = TimeZones.ToUtc(input.StartsAtLocal, input.TimeZone);
        if (startsAt <= now)
            throw Errors.StartInPast();

        return startsAt;
    }
}
