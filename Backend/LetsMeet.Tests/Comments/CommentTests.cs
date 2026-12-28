using System.Net;
using System.Net.Http.Json;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Comments.Models;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Tables;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Comments;

/// <summary>Writing, reading and removing comments, one after the other.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class CommentTests(InternalDbType type)
{
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await TwoServers.StartAsync(type);

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
    }

    [TearDown]
    public void SetClockBack()
    {
        if (_servers != null)
            _servers.Clock.Now = TwoServers.Start;
    }

    [Test]
    public async Task A_comment_is_kept_as_it_was_written()
    {
        var (ada, ben) = (await _servers.SignUpAsync("Ada"), await _servers.SignUpAsync());
        var activity = await _servers.AddActivityAsync();
        foreach (var (body, stored) in new[]
        {
            ("  See you there 👋🏽\n\tat six  ", "See you there 👋🏽\n\tat six"), ("<script>alert('x')</script> javascript:alert(1)", "<script>alert('x')</script> javascript:alert(1)"),
            (new string('é', 1000), new string('é', 1000))
        })
        {
            var (status, written) = await ada.StoreAsync(activity, body);
            var read = (await ben.ListAsync(activity)).Items[0];
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
            foreach (var comment in new[] { written, read })
            {
                Assert.That((comment.Body, comment.Author.Id, comment.Author.DisplayName, comment.ActivityId), Is.EqualTo((stored, ada.Id, "Ada", activity)));
                Assert.That((comment.CreatedAt, comment.CreatedAt.Kind), Is.EqualTo((TwoServers.Start.UtcDateTime, DateTimeKind.Utc)));
            }
            Assert.That((read.Id, read.Sequence), Is.EqualTo((written.Id, written.Sequence)));
        }
    }

    [Test]
    public async Task Input_that_makes_no_comment_is_refused()
    {
        var ada = await _servers.SignUpAsync();
        var activity = await _servers.AddActivityAsync();
        foreach (var body in new[] { "", "  \n ", new string('a', 1001), "a\0b", "a\u0007b" })
            Assert.That(await ada.WriteAsync(activity, body), Is.EqualTo("400 InvalidInput"));
        Assert.That(await ada.WriteAsync(Guid.NewGuid(), "Hello"), Is.EqualTo("404 ActivityNotFound"));
        Assert.That((await ada.ListAsync(activity)).LastSequence, Is.Zero);
    }

    [Test]
    public async Task A_comment_that_is_sent_again_is_not_another_one()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var (activity, other, id) = (await _servers.AddActivityAsync(), await _servers.AddActivityAsync(), Guid.NewGuid());
        var (_, first) = await ada.StoreAsync(activity, "Hello", id);
        var (status, second) = await ada.StoreAsync(activity, "Something else", id);
        Assert.That((status, second.Body, second.Sequence), Is.EqualTo((HttpStatusCode.OK, "Hello", first.Sequence)));
        Assert.That(await ben.WriteAsync(activity, "Hello", id), Is.EqualTo("409 CommentIdTaken"));
        Assert.That(await ada.WriteAsync(other, "Hello", id), Is.EqualTo("409 CommentIdTaken"));
        Assert.That(((await ada.ListAsync(activity)).LastSequence, (await ada.ListAsync(other)).LastSequence), Is.EqualTo((1, 0)));
        await ada.RemoveAsync(activity, id);
        var (_, removed) = await ada.StoreAsync(activity, "Hello", id);
        Assert.That((removed.Body, (await ada.ListAsync(activity)).Items), Is.EqualTo(("", Array.Empty<object>())), "it does not come back");
    }

    [Test]
    public async Task Older_comments_come_in_parts()
    {
        var ada = await _servers.SignUpAsync();
        var activity = await addWithCommentsAsync(ada.Id, 120, removed: []);
        var first = await ada.ListAsync(activity);
        Assert.That((first.LastSequence, first.HasMore), Is.EqualTo((120, true)));
        Assert.That(first.Items.Select(c => c.Sequence), Is.EqualTo(Enumerable.Range(71, 50).Reverse()));
        var second = await ada.ListAsync(activity, "?before=71&count=70");
        Assert.That(second.Items.Select(c => c.Sequence), Is.EqualTo(Enumerable.Range(1, 70).Reverse()));
        Assert.That(second.HasMore, Is.False, "exactly as many as asked for");
        Assert.That((await ada.ListAsync(activity, "?before=1")).Items, Is.Empty);
    }

    [Test]
    public async Task Whoever_was_away_gets_everything_in_several_answers()
    {
        var ada = await _servers.SignUpAsync();
        // The removals have the numbers behind the comments: 301 to 420.
        var removed = Enumerable.Range(150, 120).ToArray();
        var activity = await addWithCommentsAsync(ada.Id, 300, removed);
        var (after, added, gone, answers) = (0L, new List<long>(), new List<Guid>(), 0);
        for (var more = true; more; answers++)
        {
            var changes = await ada.ChangesAsync(activity, after);
            Assert.That(changes.LastSequence, Is.EqualTo(Math.Min(after + 200, 420)));
            added.AddRange(changes.Added.Select(c => c.Sequence));
            gone.AddRange(changes.RemovedIds);
            (after, more) = (changes.LastSequence, changes.More);
        }
        Assert.That(answers, Is.EqualTo(3));
        Assert.That(added, Is.EqualTo(Enumerable.Range(1, 300).Except(removed)));
        Assert.That((gone.Count, gone.Distinct().Count()), Is.EqualTo((120, 120)));
        foreach (var number in new[] { 420, 421, long.MaxValue })
        {
            var nothing = await ada.ChangesAsync(activity, number);
            Assert.That((nothing.Added.Count, nothing.RemovedIds.Count, nothing.LastSequence, nothing.More), Is.EqualTo((0, 0, 420, false)));
        }
    }

    [Test]
    public async Task The_author_the_host_and_a_moderator_remove_a_comment_and_nobody_else()
    {
        var (ada, host, other) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var moderator = await _servers.SignUpAsync("Mia", Permission.Moderator);
        var activity = await _servers.AddActivityAsync(host.Id);
        foreach (var remover in new[] { ada, host, moderator })
        {
            var (_, comment) = await ada.StoreAsync(activity, "Hello");
            Assert.That(await other.RemoveAsync(activity, comment.Id), Is.EqualTo("403 Forbidden"));
            Assert.That(new[] { await remover.RemoveAsync(activity, comment.Id), await remover.RemoveAsync(activity, comment.Id) }, Is.All.EqualTo("204"));
            var changes = await other.ChangesAsync(activity, comment.Sequence);
            Assert.That((changes.Added.Count, changes.RemovedIds.Single(), changes.LastSequence), Is.EqualTo((0, comment.Id, comment.Sequence + 1)));
            await using var db = _servers.Open();
            Assert.That((await db.Comments.SingleAsync(c => c.Id == comment.Id)).Body, Is.Empty, "the text is gone from the database too");
        }
        Assert.That((await other.ListAsync(activity)).Items, Is.Empty);
    }

    [Test]
    public async Task A_comment_that_is_not_there_cannot_be_removed()
    {
        var ada = await _servers.SignUpAsync();
        var (activity, other) = (await _servers.AddActivityAsync(ada.Id), await _servers.AddActivityAsync(ada.Id));
        var (_, comment) = await ada.StoreAsync(activity, "Hello");
        Assert.That(await ada.RemoveAsync(activity, Guid.NewGuid()), Is.EqualTo("404 CommentNotFound"));
        Assert.That(await ada.RemoveAsync(other, comment.Id), Is.EqualTo("404 CommentNotFound"));
        Assert.That(await ada.RemoveAsync(Guid.NewGuid(), comment.Id), Is.EqualTo("404 ActivityNotFound"));
        Assert.That((await ada.ListAsync(activity)).Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task The_eleventh_comment_of_a_minute_has_to_wait()
    {
        var ada = await _servers.SignUpAsync();
        var (activity, other, id) = (await _servers.AddActivityAsync(), await _servers.AddActivityAsync(), Guid.NewGuid());
        for (var i = 0; i < 10; i++)
        {
            Assert.That(await ada.WriteAsync(i % 2 == 0 ? activity : other, "Hello", i == 0 ? id : null), Is.EqualTo("201"));
            _servers.Clock.Now += TimeSpan.FromSeconds(1);
        }
        using var response = await ada.Client.PostAsJsonAsync($"/api/activities/{activity}/comments", new { id = Guid.NewGuid(), body = "Hello" });
        Assert.That((response.StatusCode, response.Headers.RetryAfter!.Delta), Is.EqualTo((HttpStatusCode.TooManyRequests, TimeSpan.FromSeconds(50))));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"TooManyComments\""));
        Assert.That(await ada.WriteAsync(activity, "Hello", id), Is.EqualTo("200"), "one that is stored already");
        Assert.That(await (await _servers.SignUpAsync()).WriteAsync(activity, "Hello"), Is.EqualTo("201"), "somebody else");
        _servers.Clock.Now += TimeSpan.FromSeconds(49);
        Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("429 TooManyComments"));
        _servers.Clock.Now += TimeSpan.FromSeconds(1);
        Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("201"));
    }

    [Test]
    public async Task People_go_on_talking_about_what_is_over_or_canceled()
    {
        var ada = await _servers.SignUpAsync();
        var over = await _servers.AddActivityAsync(change: a => a.StartsAt = TwoServers.Start.UtcDateTime.AddDays(-1));
        var canceled = await _servers.AddActivityAsync(change: a => a.CanceledAt = TwoServers.Start.UtcDateTime);
        foreach (var activity in new[] { over, canceled })
            Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("201"));
    }

    [Test]
    public async Task What_a_disabled_account_has_written_is_gone_for_everybody()
    {
        var (ada, cleo, host) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var activity = await _servers.AddActivityAsync(host.Id);
        var (_, comment) = await cleo.StoreAsync(activity, "Hello");
        await ada.WriteAsync(activity, "Hi");
        await using var db = _servers.Open();
        await TestAccounts.DisableAsync(db, cleo.Id);
        Assert.That((await ada.ListAsync(activity)).Items.Select(c => c.Author.Id), Is.EqualTo(new[] { ada.Id }));
        Assert.That((await ada.ChangesAsync(activity, 0)).Added.Select(c => c.Author.Id), Is.EqualTo(new[] { ada.Id }));
        Assert.That(await host.RemoveAsync(activity, comment.Id), Is.EqualTo("404 CommentNotFound"));
        Assert.That(await cleo.WriteAsync(activity, "Still here"), Is.EqualTo("401 LoginRequired"));
        Assert.That((await ada.ListAsync(activity)).LastSequence, Is.EqualTo(2), "nothing of it stays");
        await TestAccounts.DisableAsync(db, host.Id);
        foreach (var path in new[] { "comments", "comments/changes?after=0" })
            Assert.That(await ada.SendAsync("GET", $"/api/activities/{activity}/{path}"), Is.EqualTo("404 ActivityNotFound"));
        Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("404 ActivityNotFound"));
    }

    [Test]
    public async Task An_account_that_is_gone_writes_nothing_more()
    {
        var ada = await _servers.SignUpAsync();
        var activity = await _servers.AddActivityAsync();
        await using var db = _servers.Open();
        await TestAccounts.DeleteAsync(db, ada.Id);
        Assert.That(await ada.WriteAsync(activity, "Hello"), Is.EqualTo("401 LoginRequired"));
        Assert.That(await db.Comments.AnyAsync(c => c.ActivityId == activity), Is.False);
    }

    // Comments with the numbers from 1 on, and behind them a removal for each of those in the list.
    private async Task<Guid> addWithCommentsAsync(Guid authorId, int count, int[] removed)
    {
        var activity = await _servers.AddActivityAsync(change: a => a.CommentSequence = count + removed.Length);
        await using var db = _servers.Open();
        db.AddRange(Enumerable.Range(1, count).Select(number =>
        {
            var place = Array.IndexOf(removed, number);
            return new Comment
            {
                Id = Guid.NewGuid(),
                ActivityId = activity,
                AuthorId = authorId,
                Body = place < 0 ? $"Comment {number}" : "",
                Sequence = number,
                RemovedSequence = place < 0 ? null : count + place + 1,
                CreatedAt = TestRows.Now
            };
        }));
        await db.SaveChangesAsync();
        return activity;
    }
}
