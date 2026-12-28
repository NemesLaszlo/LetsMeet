using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Comments.Models;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Moderation.Models;

namespace LetsMeet.Tests.Tables;

/// <summary>Rows that are valid. A test changes only what it is about.</summary>
internal static class TestRows
{
    public static readonly DateTime Now = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    public static Activity Activity(Guid? hostId = null, Guid? id = null) => new()
    {
        Id = id ?? Guid.CreateVersion7(),
        HostId = hostId ?? Guid.NewGuid(),
        Title = "Coffee by the river",
        Description = "Bring a book.",
        Category = ActivityCategory.Drinks,
        City = "Budapest",
        Venue = "The café at the bridge ☕",
        StartsAt = Now.AddDays(7),
        TimeZone = "Europe/Budapest",
        CreatedAt = Now,
        UpdatedAt = Now
    };

    public static Comment Comment(Guid activityId, long sequence, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        ActivityId = activityId,
        AuthorId = Guid.NewGuid(),
        Body = "See you there",
        Sequence = sequence,
        CreatedAt = Now
    };

    public static Photo Photo(Guid memberId) => new() { MemberId = memberId, Width = 640, Height = 640, CreatedAt = Now };

    public static Report Report(Guid? reporterId, Guid targetId) => new()
    {
        ReporterId = reporterId,
        ReportedMemberId = Guid.NewGuid(),
        Kind = ReportKind.Comment,
        TargetId = targetId,
        Reason = ReportReason.Spam,
        CreatedAt = Now
    };

    public static OutgoingMail Mail() => new()
    {
        ToAccountId = Guid.NewGuid(),
        ActivityId = Guid.NewGuid(),
        Kind = OutgoingMailKind.Canceled,
        Title = "Coffee by the river",
        StartsAt = Now,
        TimeZone = "Europe/Budapest",
        NextAttemptAt = Now,
        CreatedAt = Now
    };
}
