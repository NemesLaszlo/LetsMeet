namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>What was reported, as it is now and not as it was when somebody reported it.</summary>
public class ReportTargetDTO
{
    /// <summary>The title of an activity, also of the one that a comment belongs to. Otherwise null.</summary>
    public required string? Title { get; init; }

    /// <summary>The description of an activity, the text of a comment, or what a member writes about themselves. Null for a photo.</summary>
    public required string? Text { get; init; }

    /// <summary>
    /// The activity to open: the one that was reported, or the one that a comment belongs to. Otherwise null, also when the account of its
    /// host is disabled, because nobody can open it then.
    /// </summary>
    public required Guid? ActivityId { get; init; }

    /// <summary>The photo to show. Otherwise null, also when the account of its owner is disabled.</summary>
    public required Guid? PhotoId { get; init; }
}
