using LetsMeet.Common.Settings;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;

namespace LetsMeet.Tests.Comments;

/// <summary>Two servers that tell each other about comments through a real Redis.</summary>
[Category("Live")]
[Category("Redis")]
[Parallelizable(ParallelScope.All)]
public sealed class RedisCommentsTests
{
    [OneTimeSetUp]
    public static void NeedServers() => LiveServers.Need();

    [Test]
    public async Task A_comment_at_one_server_reaches_the_pages_at_both(
        [Values(HttpTransportType.WebSockets, HttpTransportType.ServerSentEvents, HttpTransportType.LongPolling)] HttpTransportType transport)
    {
        await using var gate = new RedisGate(isOpen: true);
        await using var servers = await TwoServers.StartAsync(InternalDbType.Sqlite, settings: gate.Settings);
        var (ada, ben) = (servers.BrowserAt(0, (await servers.SignUpAsync()).Id), (await servers.SignUpAsync()).Id);
        var activity = await servers.AddActivityAsync();
        await using var near = await LivePage.OpenAsync(servers.BrowserAt(0, ben), transport, activity);
        await using var far = await LivePage.OpenAsync(servers.BrowserAt(1, ben), transport, activity);
        var (_, first) = await ada.StoreAsync(activity, "Hello 👋");
        await ada.RemoveAsync(activity, first.Id);
        await ada.WriteAsync(activity, "The last one");
        foreach (var page in new[] { near, far })
        {
            Assert.That(await page.HeardAsync(2), Is.EqualTo(new[] { "Hello 👋", "The last one" }));
            Assert.That(page.Removed.Single().CommentId, Is.EqualTo(first.Id));
            Assert.That(page.Added.First().CreatedAt, Is.EqualTo(first.CreatedAt));
        }
    }

    [Test]
    public async Task Installations_that_share_a_Redis_do_not_hear_each_other()
    {
        await using var oneGate = new RedisGate(isOpen: true);
        await using var twoGate = new RedisGate(isOpen: true);
        await using var one = await TwoServers.StartAsync(InternalDbType.Sqlite, settings: oneGate.Settings);
        await using var two = await TwoServers.StartAsync(InternalDbType.Sqlite, settings: twoGate.Settings);
        // The same activity in both, as in a copy of the database.
        var id = Guid.NewGuid();
        var pages = new List<LivePage>();
        foreach (var servers in new[] { one, two })
        {
            var host = (await servers.SignUpAsync()).Id;
            await servers.AddActivityAsync(host, id);
            pages.Add(await LivePage.OpenAsync(servers.BrowserAt(1, host), HttpTransportType.WebSockets, id));
        }
        await one.BrowserAt(0, (await one.SignUpAsync()).Id).WriteAsync(id, "One");
        await two.BrowserAt(0, (await two.SignUpAsync()).Id).WriteAsync(id, "Two");
        Assert.That(new[] { await pages[0].HeardAsync(1), await pages[1].HeardAsync(1) }, Is.EqualTo(new[] { new[] { "One" }, ["Two"] }));
        foreach (var page in pages)
            await page.DisposeAsync();
    }

    [Test]
    public async Task When_Redis_comes_back_open_pages_hear_again_and_what_they_missed_is_in_the_changes()
    {
        await using var gate = new RedisGate(isOpen: true);
        await using var servers = await TwoServers.StartAsync(InternalDbType.Sqlite, settings: gate.Settings);
        var (ada, ben) = (servers.BrowserAt(0, (await servers.SignUpAsync()).Id), servers.BrowserAt(1, (await servers.SignUpAsync()).Id));
        var (activity, next) = (await servers.AddActivityAsync(), await servers.AddActivityAsync());
        await using var page = await LivePage.OpenAsync(ben, HttpTransportType.WebSockets, activity);
        await using var moving = await LivePage.OpenAsync(ben, HttpTransportType.WebSockets, activity);
        await ada.WriteAsync(activity, "Before");
        await page.HeardAsync(1);
        gate.Close();
        Assert.That(await ada.WriteAsync(activity, "Meanwhile"), Is.EqualTo("201"));
        // Goes on to an activity that nobody shows at this server, which needs Redis. The page tries again until it works.
        Assert.That(() => moving.JoinAsync(next), Throws.TypeOf<HubException>());
        gate.Open();
        await eventuallyAsync(async () =>
        {
            await moving.JoinAsync(next);
            return true;
        });
        await eventuallyAsync(async () =>
        {
            servers.Clock.Now += TimeSpan.FromMinutes(1); // the pause after the failure, and the limit of the member
            await ada.WriteAsync(activity, "After");
            await ada.WriteAsync(next, "Next");
            await Task.Delay(500);
            return page.Added.Any(c => c.Body == "After") && moving.Added.Any(c => c.Body == "Next");
        });
        Assert.That(page.Added.Select(c => c.Body), Has.None.EqualTo("Next"));
        Assert.That(page.Added.Select(c => c.Id), Is.Unique);
        Assert.That((await ben.ChangesAsync(activity, 0)).Added.Take(3).Select(c => c.Body), Is.EqualTo(new[] { "Before", "Meanwhile", "After" }));
        // Whoever opens a page now is as well off as before.
        await using var fresh = await LivePage.OpenAsync(ben, HttpTransportType.WebSockets, next);
        await ada.WriteAsync(next, "Again");
        Assert.That(await fresh.HeardAsync(1), Is.EqualTo(new[] { "Again" }));
    }

    private static async Task eventuallyAsync(Func<Task<bool>> isDone)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                if (await isDone())
                    return;
            }
            catch (Exception ex) when (ex is HubException or TimeoutException)
            {
                // Not yet.
            }
            await Task.Delay(500);
        }
        Assert.Fail("It did not come back.");
    }
}
