namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>What waits for the moderators.</summary>
public class ModerationSummaryDTO
{
    /// <summary>How many reports are open.</summary>
    public required int OpenReports { get; init; }
}
