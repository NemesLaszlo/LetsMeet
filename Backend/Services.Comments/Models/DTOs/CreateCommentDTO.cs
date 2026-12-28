using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Models;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>A new comment.</summary>
public class CreateCommentDTO
{
    /// <summary>A new UUID that the browser makes. Send the comment again with the same one when the answer got lost.</summary>
    public required Guid Id { get; init; }

    /// <summary>Plain text. Spaces at its ends are taken off.</summary>
    [Required, StringLength(CommentLimits.BodyLength, MinimumLength = 1), PlainText]
    public required string Body { get; init; }
}
