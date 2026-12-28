using LetsMeet.Services.Comments.Models.DTOs;

namespace LetsMeet.Services.Comments.Hubs;

/// <summary>
/// What the server sends to the pages of an activity. The names of the methods are the names of the messages. A message can get lost, so a
/// page that sees a gap in the numbers asks <c>/api/activities/{id}/comments/changes</c>.
/// </summary>
public interface ICommentsClient
{
    /// <summary>Somebody has written a comment. It is stored already.</summary>
    Task CommentAdded(CommentDTO comment);

    /// <summary>A comment was removed.</summary>
    Task CommentRemoved(CommentRemovedDTO comment);
}
