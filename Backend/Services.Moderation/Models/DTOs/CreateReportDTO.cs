using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Models;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>Reports something to the moderators.</summary>
public class CreateReportDTO
{
    public required ReportKind Kind { get; init; }

    /// <summary>The id of the activity, comment, photo or member.</summary>
    public required Guid TargetId { get; init; }

    public required ReportReason Reason { get; init; }

    /// <summary>What a moderator should know. May be left out.</summary>
    [StringLength(ReportLimits.TextLength), PlainText]
    public string? Text { get; init; }
}
