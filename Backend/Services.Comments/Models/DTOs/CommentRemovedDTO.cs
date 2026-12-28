namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>The message of the hub <c>/hubs/comments</c> when a comment was removed.</summary>
public class CommentRemovedDTO
{
    public required Guid ActivityId { get; init; }

    public required Guid CommentId { get; init; }

    /// <summary>The number of the removal, in the same count as <c>sequence</c> of the comments.</summary>
    public required long Sequence { get; init; }
}
