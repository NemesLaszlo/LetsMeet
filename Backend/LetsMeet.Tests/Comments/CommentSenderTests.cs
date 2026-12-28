using System.Diagnostics;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Comments.Hubs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Tests.Comments;

/// <summary>What happens to a comment when the open pages cannot be told about it.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class CommentSenderTests
{
    /// <summary>What a member waits at most, after the comment is stored, for the pages of the others.</summary>
    private static readonly TimeSpan maxWait = TimeSpan.FromSeconds(2);

    [Test]
    public async Task With_a_Redis_that_never_answers_a_comment_is_stored_soon_and_the_next_one_does_not_wait()
    {
        await using var gate = new RedisGate(isOpen: false);
        await using var servers = await TwoServers.StartAsync(InternalDbType.Sqlite, settings: gate.Settings);
        var ada = servers.BrowserAt(0, (await servers.SignUpAsync()).Id);
        var activity = await servers.AddActivityAsync();
        await ada.ListAsync(activity); // the start of the application does not count
        var times = new List<TimeSpan>();
        for (var i = 0; i < 4; i++)
        {
            var watch = Stopwatch.StartNew();
            Assert.That(await ada.WriteAsync(activity, $"{i}"), Is.EqualTo("201"));
            times.Add(watch.Elapsed);
        }
        Assert.That(servers.Clock.Waits, Is.EqualTo(new[] { maxWait }), "the first one waits for Redis, the others do not even try");
        // Something else that asks Redis would wait in every one of them. On a busy computer only some are slow, so the fastest one tells.
        Assert.That(times.Skip(1).Min(), Is.LessThan(maxWait));
        Assert.That((await ada.ChangesAsync(activity, 0)).Added.Select(c => c.Body), Is.EqualTo(new[] { "0", "1", "2", "3" }));
    }

    [Test]
    public async Task After_a_failure_Redis_is_left_alone_for_five_seconds()
    {
        var connections = new BrokenRedis();
        await using var servers = await startAsync(connections);
        var (ada, activity) = (await servers.SignUpAsync(), await servers.AddActivityAsync());
        ada = servers.BrowserAt(0, ada.Id);
        foreach (var (wait, tries) in new[] { (0, 1), (4, 1), (1, 2), (4, 2), (1, 3) })
        {
            servers.Clock.Now += TimeSpan.FromSeconds(wait);
            Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("201"));
            Assert.That(connections.Tries, Is.EqualTo(tries));
        }
        connections.Works = true;
        servers.Clock.Now += TimeSpan.FromSeconds(5);
        for (var i = 0; i < 2; i++)
            await ada.WriteAsync(activity, "Hello");
        Assert.That(connections.Tries, Is.EqualTo(5), "it works again, so nothing is left out");
    }

    [Test]
    public async Task Without_Redis_a_browser_that_takes_nothing_keeps_no_comment_from_the_others()
    {
        var connections = new StuckBrowser();
        await using var servers = await startAsync(connections);
        var (ada, ben) = (servers.BrowserAt(0, (await servers.SignUpAsync()).Id), servers.BrowserAt(0, (await servers.SignUpAsync()).Id));
        var activity = await servers.AddActivityAsync();
        await using var page = await LivePage.OpenAsync(ben, HttpTransportType.ServerSentEvents, activity);
        for (var i = 0; i < 2; i++)
            Assert.That(await ada.WriteAsync(activity, $"{i}"), Is.EqualTo("201"), "that there is an answer at all: the send never ends");
        Assert.That(servers.Clock.Waits, Is.EqualTo(new[] { maxWait, maxWait }), "the second one is sent like the first");
        Assert.That(await page.HeardAsync(2), Is.EqualTo(new[] { "0", "1" }));
    }

    private static Task<TwoServers> startAsync(HubLifetimeManager<CommentsHub> connections) =>
        TwoServers.StartAsync(InternalDbType.Sqlite, addServices: services => services.AddSingleton(connections));

    /// <summary>Takes the place of the one that sends through Redis.</summary>
    private sealed class BrokenRedis : HubLifetimeManager<CommentsHub>
    {
        public int Tries { get; private set; }

        public bool Works { get; set; }

        public override Task SendGroupAsync(string groupName, string methodName, object?[] args, CancellationToken cancellationToken = default)
        {
            Tries++;
            return Works ? Task.CompletedTask : throw new TimeoutException();
        }

        public override Task OnConnectedAsync(HubConnectionContext connection) => throw new NotSupportedException();

        public override Task OnDisconnectedAsync(HubConnectionContext connection) => throw new NotSupportedException();

        public override Task SendAllAsync(string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task SendAllExceptAsync(string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task SendConnectionAsync(string connectionId, string methodName, object?[] args, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public override Task SendConnectionsAsync(IReadOnlyList<string> connectionIds, string methodName, object?[] args,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task SendGroupsAsync(IReadOnlyList<string> groupNames, string methodName, object?[] args,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task SendGroupExceptAsync(string groupName, string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task SendUserAsync(string userId, string methodName, object?[] args, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public override Task SendUsersAsync(IReadOnlyList<string> userIds, string methodName, object?[] args,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public override Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public override Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>Everybody gets the message, but one of them never takes it, so SignalR waits.</summary>
    private sealed class StuckBrowser() : DefaultHubLifetimeManager<CommentsHub>(LoggerFactory.Create(_ => { }).CreateLogger<DefaultHubLifetimeManager<CommentsHub>>())
    {
        public override async Task SendGroupAsync(string groupName, string methodName, object?[] args, CancellationToken cancellationToken = default)
        {
            await base.SendGroupAsync(groupName, methodName, args, cancellationToken);
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
}
