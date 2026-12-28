namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>An activity with everything about it.</summary>
public class ActivityDTO : ActivitySummaryDTO
{
    /// <summary>Plain text with line breaks.</summary>
    public required string Description { get; init; }

    /// <summary>The start on the clocks of the place, such as <c>2027-06-18T18:00</c>. A form that changes the activity begins with it.</summary>
    public required string StartsAtLocal { get; init; }
}
