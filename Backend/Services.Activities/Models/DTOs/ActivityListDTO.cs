namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>
/// A part of a list of activities. The list can change while somebody reads it, so the next part begins at a cursor and not at a number:
/// no activity comes twice or is left out.
/// </summary>
public class ActivityListDTO
{
    public required IReadOnlyList<ActivitySummaryDTO> Items { get; init; }

    /// <summary>Send it as <c>cursor</c> to get the next part. Null: this was the last one. Its form can change.</summary>
    public required string? NextCursor { get; init; }
}
