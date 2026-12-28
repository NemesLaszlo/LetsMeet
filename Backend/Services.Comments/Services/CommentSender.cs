using LetsMeet.Services.Comments.Hubs;
using LetsMeet.Services.Comments.Models.DTOs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Services.Comments.Services;

internal sealed class CommentSender(IHubContext<CommentsHub, ICommentsClient> hub, HubLifetimeManager<CommentsHub> connections, TimeProvider time,
    ILogger<CommentSender> log) : ICommentSender
{
    // Whoever wrote the comment waits for this.
    private static readonly TimeSpan maxWait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan pause = TimeSpan.FromSeconds(5);

    // Without Redis a send only gets slow when a browser does not take its messages, and that is no reason to keep them from the others.
    private readonly bool _usesRedis = connections is not DefaultHubLifetimeManager<CommentsHub>;

    // When the last send failed, or null. One object, because several requests read and write it.
    private volatile object? _failedAt;

    public Task SendAddedAsync(CommentDTO comment) => sendAsync(comment.ActivityId, pages => pages.CommentAdded(comment));

    public Task SendRemovedAsync(CommentRemovedDTO comment) => sendAsync(comment.ActivityId, pages => pages.CommentRemoved(comment));

    private async Task sendAsync(Guid activityId, Func<ICommentsClient, Task> send)
    {
        if (_failedAt is long failedAt && time.GetElapsedTime(failedAt) < pause)
            return;

        try
        {
            await send(hub.Clients.Group(CommentsHub.GroupOf(activityId))).WaitAsync(maxWait, time);
            _failedAt = null;
        }
        catch (Exception ex)
        {
            if (!_usesRedis)
            {
                log.LogDebug(ex, "A browser does not take the messages about comments. SignalR closes its connection");
                return;
            }

            _failedAt = time.GetTimestamp();
            log.LogWarning(ex, "Redis did not take the message about a comment. The comment is stored, but open pages show it up to half a minute "
                + "later. The next try is in {Pause}. Check the server in CacheSettings:RedisCacheSettings:Configuration", pause);
        }
    }
}
