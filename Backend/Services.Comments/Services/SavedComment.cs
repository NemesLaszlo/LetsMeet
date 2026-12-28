using LetsMeet.Services.Comments.Models.DTOs;

namespace LetsMeet.Services.Comments.Services;

/// <summary>The answer to a comment that somebody has sent.</summary>
/// <param name="Comment">The comment as it is stored.</param>
/// <param name="IsNew">False when it was stored before, because the browser sent it a second time.</param>
public sealed record SavedComment(CommentDTO Comment, bool IsNew);
