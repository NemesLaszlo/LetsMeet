using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>An activity as lists show it.</summary>
public class ActivitySummaryDTO
{
    public required Guid Id { get; init; }

    public required string Title { get; init; }

    /// <summary>The first 150 characters of the description.</summary>
    public required string Excerpt { get; init; }

    public required ActivityCategory Category { get; init; }

    public required string City { get; init; }

    public required string Venue { get; init; }

    /// <summary>In UTC.</summary>
    public required DateTime StartsAt { get; init; }

    /// <summary>The time zone of the place, such as <c>America/New_York</c>.</summary>
    public required string TimeZone { get; init; }

    public required bool Canceled { get; init; }

    public required MemberCardDTO Host { get; init; }

    /// <summary>How many go, the host included.</summary>
    public required int AttendeeCount { get; init; }

    /// <summary>The first five of them, the host first.</summary>
    public required IReadOnlyList<MemberCardDTO> Attendees { get; init; }

    /// <summary>Whether the reader goes.</summary>
    public required bool IsGoing { get; init; }

    /// <summary>Whether the reader is the host.</summary>
    public required bool IsHost { get; init; }
}
