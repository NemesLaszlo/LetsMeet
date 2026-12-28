using LetsMeet.Common.Settings;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Comments;

/// <summary>What happens when people write and remove at the same moment, on two servers.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class CommentRaceTests(InternalDbType type)
{
    // One time can go well by chance.
    private const int Times = 8;

    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await TwoServers.StartAsync(type);

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
    }

    [Test]
    public async Task Fifty_comments_at_once_have_the_numbers_1_to_50_and_a_reader_misses_none()
    {
        var members = await _servers.SignUpAsync(10);
        var reader = await _servers.SignUpAsync();
        var activity = await _servers.AddActivityAsync();
        var writing = Task.WhenAll(Enumerable.Range(0, 50).Select(i => members[i % 10].WriteAsync(activity, $"Comment {i}")));
        // Asks as fast as it can, and never for anything that it has been told already.
        var (after, read) = (0L, new List<(long Number, string Body)>());
        for (var last = false; !last;)
        {
            last = writing.IsCompleted;
            var changes = await reader.ChangesAsync(activity, after);
            read.AddRange(changes.Added.Select(c => (c.Sequence, c.Body)));
            after = changes.LastSequence;
        }
        Assert.That(await writing, Is.All.EqualTo("201"));
        Assert.That(read.Select(c => c.Number), Is.EqualTo(Enumerable.Range(1, 50)));
        Assert.That(read.Select(c => c.Body), Is.EquivalentTo(Enumerable.Range(0, 50).Select(i => $"Comment {i}")));
    }

    [Test]
    public async Task The_same_comment_several_times_at_once_is_stored_once()
    {
        var activity = await _servers.AddActivityAsync();
        for (var time = 0; time < Times; time++)
        {
            var (ada, id) = (await _servers.SignUpAsync(), Guid.NewGuid());
            var second = _servers.BrowserOf(ada.Id);
            var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => (i % 2 == 0 ? ada : second).WriteAsync(activity, "Hello", id)));
            Assert.That(answers, Is.EquivalentTo(new[] { "201", "200", "200", "200", "200", "200" }));
        }
        Assert.That((await (await _servers.SignUpAsync()).ListAsync(activity)).LastSequence, Is.EqualTo(Times), "no number is lost");
    }

    [Test]
    public async Task The_same_id_for_two_activities_at_once_belongs_to_one()
    {
        var (one, two) = (await _servers.AddActivityAsync(), await _servers.AddActivityAsync());
        for (var time = 0; time < Times; time++)
        {
            var (ada, id) = (await _servers.SignUpAsync(), Guid.NewGuid());
            var second = _servers.BrowserOf(ada.Id);
            Assert.That(await Task.WhenAll(ada.WriteAsync(one, "Hello", id), second.WriteAsync(two, "Hello", id)), Is.EquivalentTo(new[] { "201", "409 CommentIdTaken" }));
        }
    }

    [Test]
    public async Task Twenty_comments_of_one_member_at_once_do_not_pass_the_limit()
    {
        var ada = await _servers.SignUpAsync();
        var second = _servers.BrowserOf(ada.Id);
        var activity = await _servers.AddActivityAsync();
        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => (i % 2 == 0 ? ada : second).WriteAsync(activity, "Hello")));
        Assert.That((answers.Count(a => a == "201"), answers.Count(a => a == "429 TooManyComments")), Is.EqualTo((10, 10)));
    }

    [Test]
    public async Task A_reader_ends_with_what_is_there_while_others_write_and_remove()
    {
        var host = await _servers.SignUpAsync();
        var activity = await _servers.AddActivityAsync(host.Id);
        var members = await _servers.SignUpAsync(8);
        var reader = await _servers.SignUpAsync();
        var working = Task.WhenAll(members.Select(async member =>
        {
            for (var i = 0; i < 5; i++)
            {
                var (_, comment) = await member.StoreAsync(activity, $"{i}");
                if (i % 2 == 0) // at once, by two people
                    Assert.That(await Task.WhenAll(member.RemoveAsync(activity, comment.Id), host.RemoveAsync(activity, comment.Id)), Is.All.EqualTo("204"));
            }
        }));
        // What a page does with the changes.
        var (after, shown, removed) = (0L, new HashSet<Guid>(), new HashSet<Guid>());
        for (var last = false; !last;)
        {
            last = working.IsCompleted;
            var changes = await reader.ChangesAsync(activity, after);
            shown.UnionWith(changes.Added.Select(c => c.Id));
            removed.UnionWith(changes.RemovedIds);
            shown.ExceptWith(removed);
            after = changes.LastSequence;
        }
        await working;
        var list = await reader.ListAsync(activity);
        Assert.That(shown, Is.EquivalentTo(list.Items.Select(c => c.Id)));
        Assert.That((list.Items.Count, list.LastSequence, after), Is.EqualTo((16, 40 + 24, 40 + 24)), "each comment is removed once");
    }

    [Test]
    public async Task Nothing_is_left_when_the_activity_is_deleted_meanwhile()
    {
        var host = await _servers.SignUpAsync();
        var members = await _servers.SignUpAsync(6);
        for (var time = 0; time < Times; time++)
        {
            var activity = await _servers.AddActivityAsync(host.Id);
            var writing = members.Take(3).Select(m => m.WriteAsync(activity, "Hello")).ToArray();
            var delete = host.DeleteAsync(activity);
            writing = [.. writing, .. members.Skip(3).Select(m => m.WriteAsync(activity, "Hello"))];
            Assert.That(await delete, Is.EqualTo("204"));
            Assert.That(await Task.WhenAll(writing), Is.All.EqualTo("201").Or.EqualTo("404 ActivityNotFound"));
            await using var db = _servers.Open();
            Assert.That(await db.Comments.AnyAsync(c => c.ActivityId == activity), Is.False);
        }
    }

    [Test]
    public async Task Joining_canceling_and_writing_at_once_never_fail()
    {
        var host = await _servers.SignUpAsync();
        var members = await _servers.SignUpAsync(4);
        for (var time = 0; time < 5; time++)
        {
            var activity = await _servers.AddActivityAsync(host.Id);
            var writing = members.Select(m => m.WriteAsync(activity, "Hello")).ToArray();
            var joining = members.Select(m => m.JoinAsync(activity)).ToArray();
            Assert.That(await host.CancelAsync(activity), Is.EqualTo("200"));
            Assert.That(await Task.WhenAll(writing), Is.All.EqualTo("201"));
            Assert.That(await Task.WhenAll(joining), Is.All.EqualTo("204").Or.EqualTo("409 ActivityCanceled"));
        }
    }
}
