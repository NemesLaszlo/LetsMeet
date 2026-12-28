using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LetsMeet.Services.Comments.Hubs;

/// <summary>
/// Tells the open pages of an activity about its comments. It only sends: a comment is written with <c>POST</c>, so that it is stored
/// also while this connection is down.
/// </summary>
[Authorize(nameof(Permission.Public))]
public class CommentsHub : Hub<ICommentsClient>
{
    public const string Path = "/hubs/comments";

    /// <summary>
    /// From now on this connection hears about the comments of the activity. SignalR forgets it when the connection breaks, so a page calls
    /// this again after each new connection, and then asks for the changes.
    /// </summary>
    /// <param name="activityId">The activity.</param>
    /// <exception cref="HubException">Its message is the name of an <see cref="ErrorCode"/>: <c>ActivityNotFound</c>.</exception>
    public Task JoinActivity(Guid activityId) => throw new HubException(Errors.NotBuiltYet().Message);
}
