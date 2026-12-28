using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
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
        var (startsAt, createdAt) = (startOf(input), now);
        // The one that has to be a day old before the next is allowed. Two requests at once can pass the limit by one.
        var blocking = await db.Activities.Where(a => a.HostId == hostId && a.CreatedAt > createdAt - day).OrderByDescending(a => a.CreatedAt)
            .Skip(settings.CurrentValue.MaxPerDay - 1).Select(a => (DateTime?)a.CreatedAt).FirstOrDefaultAsync(cancelToken);
        if (blocking is { } oldest)
            throw Errors.TooManyActivities(oldest + day - createdAt);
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
        await accounts.SaveForAsync(hostId, () => db.SaveChangesAsync(cancelToken), cancelToken);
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
        if ((before.StartsAt, before.TimeZone, before.City, before.Venue) != (after.StartsAt, after.TimeZone, after.City, after.Venue))
            await mails.WriteRoundAsync(after, OutgoingMailKind.Changed, memberId, cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    public async Task SetCanceledAsync(Guid id, Guid memberId, bool canceled, CancellationToken cancelToken)
    {
        await using var transaction = await db.BeginAsync(cancelToken);
        var activity = await lockOwnAsync(id, memberId, cancelToken);
        if (activity.CanceledAt != null == canceled)
            return;
        var changedAt = now;
        await db.Activities.Where(a => a.Id == id).ExecuteUpdateAsync(a => a
            .SetProperty(x => x.CanceledAt, canceled ? changedAt : null)
            .SetProperty(x => x.UpdatedAt, changedAt), cancelToken);
        await mails.WriteRoundAsync(activity, canceled ? OutgoingMailKind.Canceled : OutgoingMailKind.Reactivated, memberId, cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    public async Task DeleteAsync(Guid id, Guid memberId, bool isModerator, CancellationToken cancelToken)
    {
        // The host never changes, so this needs no lock.
        var activity = await visibility.VisibleActivities.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancelToken)
            ?? throw Errors.ActivityNotFound();
        if (activity.HostId != memberId && !isModerator)
            throw Errors.NotHost();
        if (!await removal.RemoveAsync(id, memberId, cancelToken))
            throw Errors.ActivityNotFound();
    }

    /// <summary>Holds an activity that the member can still change: the host's own, before it starts.</summary>
    private async Task<Activity> lockOwnAsync(Guid id, Guid memberId, CancellationToken cancelToken)
    {
        await db.LockAsync(id, cancelToken);
        var activity = await visibility.VisibleActivities.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancelToken)
            ?? throw Errors.ActivityNotFound();
        if (activity.HostId != memberId)
            throw Errors.NotHost();
        return activity.StartsAt > now ? activity : throw Errors.ActivityStarted();
    }

    private DateTime startOf(SaveActivityDTO input)
    {
        var startsAt = TimeZones.ToUtc(input.StartsAtLocal, input.TimeZone);
        return startsAt > now ? startsAt : throw Errors.StartInPast();
    }
}
