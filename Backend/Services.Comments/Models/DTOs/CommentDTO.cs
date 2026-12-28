using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>A comment on an activity.</summary>
public class CommentDTO
{
    public required Guid Id { get; init; }

    public required Guid ActivityId { get; init; }

    public required MemberCardDTO Author { get; init; }

    /// <summary>
    /// Plain text with line breaks. Show it as text: it is not checked for HTML. It is empty only in the answer to a comment that is sent
    /// again and was removed meanwhile. Do not show that one.
    /// </summary>
    public required string Body { get; init; }

    /// <summary>
    /// Comments are ordered by this number. New and removed comments of an activity share one count, so after a removal a number is missing.
    /// </summary>
    public required long Sequence { get; init; }

    public required DateTime CreatedAt { get; init; }
}
