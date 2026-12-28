using System.Collections.Concurrent;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Database;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Comments;

/// <summary>What open pages hear, once for each transport. The pages are at the server that takes the comments; no Redis is needed for that.</summary>
[TestFixture(HttpTransportType.WebSockets)]
[TestFixture(HttpTransportType.ServerSentEvents)]
[TestFixture(HttpTransportType.LongPolling)]
[Parallelizable(ParallelScope.Self)]
public sealed class LiveCommentsTests(HttpTransportType transport)
{
    private readonly Doorkeeper _doorkeeper = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await TwoServers.StartAsync(DbType.Sqlite,
        addServices: services => services.Configure<HubOptions>(options => options.AddFilter(_doorkeeper)));

    [OneTimeTearDown]
    public ValueTask Stop() => _servers.DisposeAsync();

    [Test]
    public async Task An_open_page_hears_about_a_comment_and_its_removal_once()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var activity = await _servers.AddActivityAsync();
        await using var page = await LivePage.OpenAsync(ben, transport, activity);
        var (_, written) = await ada.StoreAsync(activity, "Hello 👋");
        await ada.StoreAsync(activity, "Hello 👋", written.Id); // sent again, because the answer got lost
        await ada.RemoveAsync(activity, written.Id);
        await ada.RemoveAsync(activity, written.Id);
        await ada.WriteAsync(activity, "The last one");
        Assert.That(await page.HeardAsync(2), Is.EqualTo(new[] { "Hello 👋", "The last one" }));
        var heard = page.Added.First();
        Assert.That((heard.Id, heard.ActivityId, heard.Sequence, heard.Author.Id, heard.CreatedAt),
            Is.EqualTo((written.Id, activity, written.Sequence, ada.Id, written.CreatedAt)));
        var removed = page.Removed.Single();
        Assert.That((removed.ActivityId, removed.CommentId, removed.Sequence), Is.EqualTo((activity, written.Id, written.Sequence + 1)));
    }

    [Test]
    public async Task A_page_hears_only_about_the_activity_that_it_shows_now()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var (before, now, other) = (await _servers.AddActivityAsync(), await _servers.AddActivityAsync(), await _servers.AddActivityAsync());
        await using var page = await LivePage.OpenAsync(ben, transport, before);
        await page.JoinAsync(now);
        await page.JoinAsync(now); // a page that is not sure asks again
        foreach (var activity in new[] { before, other, now })
            await ada.WriteAsync(activity, $"{activity}");
        await ada.WriteAsync(now, "The last one");
        Assert.That(await page.HeardAsync(2), Is.EqualTo(new[] { $"{now}", "The last one" }));
    }

    [Test]
    public async Task An_activity_that_nobody_sees_cannot_be_joined()
    {
        var (ben, host) = (await signUpAsync(), await signUpAsync());
        var hidden = await _servers.AddActivityAsync(host.Id);
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, host.Id);
        await using var page = await LivePage.OpenAsync(ben, transport);
        foreach (var id in new[] { hidden, Guid.NewGuid() })
            Assert.That(() => page.JoinAsync(id), Throws.TypeOf<HubException>().With.Message.EndsWith("HubException: ActivityNotFound"));
    }

    [Test]
    public async Task Whoever_is_signed_out_gets_no_connection()
    {
        var ben = await signUpAsync();
        ben.Client.DefaultRequestHeaders.Clear();
        Assert.That(() => LivePage.OpenAsync(ben, transport), Throws.Exception.With.Message.Contains("401"));
    }

    [Test]
    public async Task A_page_that_was_away_misses_nothing()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var activity = await _servers.AddActivityAsync();
        await using (await LivePage.OpenAsync(ben, transport, activity))
            await ada.WriteAsync(activity, "Before");
        var known = (await ben.ListAsync(activity)).LastSequence;
        await ada.WriteAsync(activity, "Meanwhile");
        await using var page = await LivePage.OpenAsync(ben, transport, activity);
        await ada.WriteAsync(activity, "After");
        // Joined first and asked then, so nothing falls between the two. What comes twice has the same id.
        var changes = await ben.ChangesAsync(activity, known);
        Assert.That(changes.Added.Select(c => c.Body), Is.EqualTo(new[] { "Meanwhile", "After" }));
        Assert.That(await page.HeardAsync(1), Is.EqualTo(new[] { "After" }));
        Assert.That(page.Added.Single().Id, Is.EqualTo(changes.Added[1].Id));
    }

    [Test]
    public async Task Whoever_sends_too_much_is_disconnected_and_the_others_stay()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var activity = await _servers.AddActivityAsync();
        await using var page = await LivePage.OpenAsync(ben, transport, activity);
        await using var rude = await LivePage.OpenAsync(ada, transport, activity);
        Assert.That(() => rude.CallAsync("JoinActivity", new string('x', CommentLimits.MaxHubMessageSize)), Throws.Exception);
        await rude.Closed;
        await ada.WriteAsync(activity, "Hello");
        Assert.That(await page.HeardAsync(1), Is.EqualTo(new[] { "Hello" }));
    }

    [Test]
    public async Task Very_many_messages_leave_a_connection_in_one_activity()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var activities = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _servers.AddActivityAsync()));
        await using var page = await LivePage.OpenAsync(ben, transport);
        await Task.WhenAll(Enumerable.Range(0, 200).Select(i => page.JoinAsync(activities[i % 5])));
        await page.JoinAsync(activities[2]);
        foreach (var activity in activities)
            await ada.WriteAsync(activity, $"{activity}");
        await ada.WriteAsync(activities[2], "The last one");
        Assert.That(await page.HeardAsync(2), Is.EqualTo(new[] { $"{activities[2]}", "The last one" }));
    }

    [Test]
    public async Task Whoever_is_sent_away_hears_nothing_more()
    {
        var (ada, ben) = (await signUpAsync(), await signUpAsync());
        var activity = await _servers.AddActivityAsync();
        await using var page = await LivePage.OpenAsync(ben, transport, activity);
        await using var other = await LivePage.OpenAsync(ada, transport, activity);
        await ada.WriteAsync(activity, "Before");
        await page.HeardAsync(1);
        _doorkeeper.SendAway(ben.Id);
        await page.Closed;
        await ada.WriteAsync(activity, "After");
        Assert.That(await other.HeardAsync(2), Is.EqualTo(new[] { "Before", "After" }));
        Assert.That(page.Added.Select(c => c.Body), Is.EqualTo(new[] { "Before" }));
    }

    // Everybody at the first server: without Redis the second one tells nobody there.
    private async Task<Browser> signUpAsync() => _servers.BrowserAt(0, (await _servers.SignUpAsync()).Id);

    /// <summary>
    /// Closes the connections of an account, as a login does when a session ends. It is a filter for all hubs, and this hub has options of
    /// its own, which must not leave it out.
    /// </summary>
    private sealed class Doorkeeper : IHubFilter
    {
        private readonly ConcurrentDictionary<HubCallerContext, Guid> _connections = new();

        public Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
        {
            _connections[context.Context] = context.Context.User!.GetAccountId();
            return next(context);
        }

        public void SendAway(Guid accountId)
        {
            foreach (var (connection, _) in _connections.Where(c => c.Value == accountId))
                connection.Abort();
        }
    }
}
