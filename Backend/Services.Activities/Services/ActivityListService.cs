using System.Linq.Expressions;
using LetsMeet.Common;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities.Services;

internal sealed class ActivityListService(IActivitiesDbContext db, IMemberVisibility members, TimeProvider time) : IActivityListService
{
    private DateTime now => time.GetUtcNow().UtcDateTime;

    public async Task<ActivityDTO> GetAsync(Guid id, Guid readerId, CancellationToken cancelToken)
    {
        var row = await rowsOf(db.Activities.Where(a => a.Id == id), readerId, ActivityLimits.DescriptionLength).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.ActivityNotFound();

        var attendees = await firstAttendeesAsync([row], cancelToken);
        return new ActivityDTO
        {
            Id = row.Id,
            Title = row.Title,
            Excerpt = excerptOf(row.Text),
            Category = row.Category,
            City = row.City,
            Venue = row.Venue,
            StartsAt = row.StartsAt,
            TimeZone = row.TimeZone,
            Canceled = row.Canceled,
            Host = row.Host,
            AttendeeCount = row.AttendeeCount,
            Attendees = attendees[row.Id],
            IsGoing = row.IsGoing,
            IsHost = row.Host.Id == readerId,
            Description = row.Text,
            StartsAtLocal = TimeZones.ToLocal(row.StartsAt, row.TimeZone)
        };
    }

    public Task<ActivityListDTO> ListAsync(Guid readerId, QueryActivityDTO query, CancellationToken cancelToken)
    {
        var from = query.From?.UtcDateTime ?? now;

        var activities = db.Activities.Where(a => a.StartsAt >= from);
        return partOfAsync(query.Filter switch
        {
            ActivityFilter.Going => activities.Where(attendedBy(readerId)),
            ActivityFilter.Hosting => activities.Where(a => a.HostId == readerId),
            _ => activities
        }, readerId, query.Cursor, query.Count, latestFirst: false, cancelToken);
    }

    public async Task<ActivityListDTO> ListOfMemberAsync(Guid memberId, Guid readerId, QueryMemberActivityDTO query, CancellationToken cancelToken)
    {
        if (!await members.VisibleMembers.AnyAsync(m => m.Id == memberId, cancelToken))
            throw Errors.MemberNotFound();

        var currentTime = now;
        return await partOfAsync(query.Kind switch
        {
            MemberActivityKind.Upcoming => db.Activities.Where(attendedBy(memberId)).Where(a => a.StartsAt > currentTime),
            MemberActivityKind.Past => db.Activities.Where(attendedBy(memberId)).Where(a => a.StartsAt <= currentTime),
            _ => db.Activities.Where(a => a.HostId == memberId)
        }, readerId, query.Cursor, query.Count, latestFirst: query.Kind != MemberActivityKind.Upcoming, cancelToken);
    }

    private Expression<Func<Activity, bool>> attendedBy(Guid memberId) =>
        activity => db.Attendances.Any(a => a.ActivityId == activity.Id && a.MemberId == memberId);

    private async Task<ActivityListDTO> partOfAsync(IQueryable<Activity> activities, Guid readerId, string? cursor, int count, bool latestFirst,
        CancellationToken cancelToken)
    {
        if (!string.IsNullOrEmpty(cursor))
        {
            // The first condition says nothing new. It is there for the index, which "or" alone does not use.
            var (startsAt, id) = ActivityCursor.Parse(cursor);
            activities = latestFirst
                ? activities.Where(a => a.StartsAt <= startsAt && (a.StartsAt < startsAt || a.Id < id))
                : activities.Where(a => a.StartsAt >= startsAt && (a.StartsAt > startsAt || a.Id > id));
        }

        var rows = rowsOf(activities, readerId, ActivityLimits.ExcerptLength + 1);
        rows = latestFirst
            ? rows.OrderByDescending(r => r.StartsAt).ThenByDescending(r => r.Id)
            : rows.OrderBy(r => r.StartsAt).ThenBy(r => r.Id);

        // One more than asked for tells whether there is another part.
        var read = await rows.Take(count + 1).ToListAsync(cancelToken);
        var part = read.Take(count).ToList();
        var attendees = await firstAttendeesAsync(part, cancelToken);

        return new ActivityListDTO
        {
            Items =
            [
                .. part.Select(row => new ActivitySummaryDTO
                {
                    Id = row.Id,
                    Title = row.Title,
                    Excerpt = excerptOf(row.Text),
                    Category = row.Category,
                    City = row.City,
                    Venue = row.Venue,
                    StartsAt = row.StartsAt,
                    TimeZone = row.TimeZone,
                    Canceled = row.Canceled,
                    Host = row.Host,
                    AttendeeCount = row.AttendeeCount,
                    Attendees = attendees[row.Id],
                    IsGoing = row.IsGoing,
                    IsHost = row.Host.Id == readerId
                })
            ],
            NextCursor = read.Count > count ? new ActivityCursor(part[^1].StartsAt, part[^1].Id).ToString() : null
        };
    }

    /// <summary>
    /// What a page shows of activities. Those whose host is not visible are left out, and among those who go nobody counts who is not.
    /// </summary>
    private IQueryable<Row> rowsOf(IQueryable<Activity> activities, Guid readerId, int textLength)
    {
        var goers = visibleGoers();
        return activities.Join(members.VisibleMembers, activity => activity.HostId, host => host.Id, (activity, host) => new Row
        {
            Id = activity.Id,
            Title = activity.Title,
            Text = activity.Description.Substring(0, textLength),
            Category = activity.Category,
            City = activity.City,
            Venue = activity.Venue,
            StartsAt = activity.StartsAt,
            TimeZone = activity.TimeZone,
            Canceled = activity.CanceledAt != null,
            Host = host,
            AttendeeCount = goers.Count(g => g.ActivityId == activity.Id),
            IsGoing = db.Attendances.Any(a => a.ActivityId == activity.Id && a.MemberId == readerId)
        });
    }

    /// <summary>The first few who go to each activity, the host before all others.</summary>
    private async Task<Dictionary<Guid, IReadOnlyList<MemberCardDTO>>> firstAttendeesAsync(IReadOnlyList<Row> rows, CancellationToken cancelToken)
    {
        // One query for the whole list, and a few rows for each activity, however many go.
        var ids = rows.Select(r => r.Id).ToList();
        var goers = visibleGoers().Where(g => ids.Contains(g.ActivityId));
        var first = await db.Activities.Where(a => ids.Contains(a.Id))
            .SelectMany(a => goers.Where(g => g.ActivityId == a.Id).OrderBy(g => g.JoinedAt).ThenBy(g => g.Member.Id)
                .Take(ActivityLimits.AttendeesInList))
            .ToListAsync(cancelToken);

        var ofActivity = first.OrderBy(g => g.JoinedAt).ToLookup(g => g.ActivityId, g => g.Member);
        return rows.ToDictionary(r => r.Id, IReadOnlyList<MemberCardDTO> (r) =>
            [.. ofActivity[r.Id].Where(member => member.Id != r.Host.Id).Prepend(r.Host).Take(ActivityLimits.AttendeesInList)]);
    }

    private IQueryable<Goer> visibleGoers() => db.Attendances.Join(members.VisibleMembers, a => a.MemberId, m => m.Id,
        (attendance, member) => new Goer { ActivityId = attendance.ActivityId, JoinedAt = attendance.CreatedAt, Member = member });

    /// <param name="text">At least one character more than the excerpt has, if there is one: SQL Server cuts an emoji in half too.</param>
    private static string excerptOf(string text)
    {
        if (text.Length <= ActivityLimits.ExcerptLength)
            return text;

        // An emoji is two characters. Half of one would arrive as a question mark.
        var end = ActivityLimits.ExcerptLength;
        return text[..(char.IsHighSurrogate(text[end - 1]) ? end - 1 : end)];
    }

    private sealed class Row
    {
        public required Guid Id { get; init; }

        public required string Title { get; init; }

        /// <summary>The beginning of the description.</summary>
        public required string Text { get; init; }

        public required ActivityCategory Category { get; init; }

        public required string City { get; init; }

        public required string Venue { get; init; }

        public required DateTime StartsAt { get; init; }

        public required string TimeZone { get; init; }

        public required bool Canceled { get; init; }

        public required MemberCardDTO Host { get; init; }

        public required int AttendeeCount { get; init; }

        public required bool IsGoing { get; init; }
    }

    private sealed class Goer
    {
        public required Guid ActivityId { get; init; }

        public required DateTime JoinedAt { get; init; }

        public required MemberCardDTO Member { get; init; }
    }
}
