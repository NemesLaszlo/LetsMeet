using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Activities.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Comments.Hubs;

/// <summary>
/// Tells the open pages of an activity about its comments. It only sends: a comment is written with <c>POST</c>, so that it is stored
/// also while this connection is down.
/// </summary>
[Authorize(nameof(Permission.Public))]
public class CommentsHub(IActivityVisibility visibility) : Hub<ICommentsClient>
{
    public const string Path = "/hubs/comments";

    private const string Joined = "activity";

    /// <summary>
    /// From now on this connection hears about the comments of the activity, and no more about those of the one before. SignalR forgets it
    /// when the connection breaks, so a page calls this again after each new connection, and then asks for the changes.
    /// </summary>
    /// <param name="activityId">The activity.</param>
    /// <exception cref="HubException">Its message is the name of an <see cref="ErrorCode"/>: <c>ActivityNotFound</c>.</exception>
    public async Task JoinActivity(Guid activityId)
    {
        if (!await visibility.VisibleActivities.AnyAsync(a => a.Id == activityId, Context.ConnectionAborted))
            throw new HubException($"{ErrorCode.ActivityNotFound}");
        // A page shows one activity. Without this, a connection could collect all of them, and each one costs a subscription in Redis.
        if (Context.Items.Remove(Joined, out var before))
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupOf((Guid)before!), Context.ConnectionAborted);
        Context.Items[Joined] = activityId;
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(activityId), Context.ConnectionAborted);
    }

    internal static string GroupOf(Guid activityId) => $"activity:{activityId}";
}
