using LetsMeet.Services.Comments.Models.DTOs;

namespace LetsMeet.Services.Comments.Services;

/// <summary>
/// Tells the open pages of an activity what happened to its comments. Call it after the commit. It never fails and never takes long: a page
/// that does not hear about something asks for the changes.
/// </summary>
public interface ICommentSender
{
    Task SendAddedAsync(CommentDTO comment);

    Task SendRemovedAsync(CommentRemovedDTO comment);
}
