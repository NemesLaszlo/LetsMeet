using System.ComponentModel.DataAnnotations;

namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>What a moderator decided.</summary>
public class CloseReportDTO
{
    /// <summary>
    /// <c>Dismissed</c>, <c>Handled</c> or <c>Removed</c>. The last one also removes the thing, and does not work for a member.
    /// </summary>
    [AllowedValues(ReportResolution.Dismissed, ReportResolution.Handled, ReportResolution.Removed,
        ErrorMessage = "A report is closed as Dismissed, Handled or Removed.")]
    public required ReportResolution Resolution { get; init; }
}
