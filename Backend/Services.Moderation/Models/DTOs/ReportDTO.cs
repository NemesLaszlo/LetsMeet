using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>A report with everything that a moderator needs to decide.</summary>
public class ReportDTO : ReportSummaryDTO
{
    /// <summary>What the reporter wrote, perhaps empty. Always empty when the report is about the moderator who reads it.</summary>
    public required string Text { get; init; }

    /// <summary>Who sent it. Null when the account is disabled or deleted, and when the report is about the moderator who reads it.</summary>
    public required MemberCardDTO? Reporter { get; init; }

    /// <summary>The id of the activity, comment, photo or member.</summary>
    public required Guid TargetId { get; init; }

    /// <summary>What the thing says now. Null when it does not exist any more.</summary>
    public required ReportTargetDTO? Target { get; init; }

    public required ReportResolution Resolution { get; init; }

    public required DateTime? ClosedAt { get; init; }
}
