using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Email.Models;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Activities;

/// <summary>What happens when people act at the same moment, on two servers.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ActivityRaceTests(InternalDbType type)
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
    public async Task Twenty_joins_at_once_give_one_row_each()
    {
        var ada = await _servers.SignUpAsync();
        var id = (await ada.CreateAsync()).Id;
        var members = await _servers.SignUpAsync(20);
        // Each one clicks twice, and somebody looks at the list meanwhile.
        var joins = members.Concat(members).Select(m => m.JoinAsync(id)).ToArray();
        var reads = Enumerable.Range(0, 5).Select(_ => ada.SendAsync("GET", "/api/activities?filter=Going")).ToArray();
        Assert.That(await Task.WhenAll(joins), Is.All.EqualTo("204"));
        Assert.That(await Task.WhenAll(reads), Is.All.EqualTo("200"));
        await using var db = _servers.Open();
        Assert.That(await db.Attendances.Where(a => a.ActivityId == id).Select(a => a.MemberId).ToListAsync(), Is.EquivalentTo(members.Select(m => m.Id).Append(ada.Id)));
        Assert.That((await ada.ReadAsync(id)).AttendeeCount, Is.EqualTo(21));
    }

    [Test]
    public async Task A_cancel_that_is_sent_twice_is_one_change_and_one_round()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var second = _servers.BrowserOf(ada.Id);
        for (var time = 0; time < Times; time++)
        {
            var id = (await ada.CreateAsync()).Id;
            await ben.JoinAsync(id);
            Assert.That(await Task.WhenAll(ada.CancelAsync(id), second.CancelAsync(id), ada.CancelAsync(id), second.CancelAsync(id)), Is.All.EqualTo("200"));
            await using var db = _servers.Open();
            Assert.That((await db.Activities.SingleAsync(a => a.Id == id)).MailRounds, Is.EqualTo(1));
            Assert.That(await _servers.MailsAboutAsync(id), Is.EqualTo(new[] { (ben.Id, OutgoingMailKind.Canceled) }));
        }
    }

    [Test]
    public async Task An_edit_never_lands_on_a_canceled_activity()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var second = _servers.BrowserOf(ada.Id);
        for (var time = 0; time < Times; time++)
        {
            var id = (await ada.CreateAsync()).Id;
            await ben.JoinAsync(id);
            var (edit, cancel) = (second.EditAsync(id, ActivityCalls.Form(title: "Tea", city: "Vienna")), ada.CancelAsync(id));
            Assert.That(await cancel, Is.EqualTo("200"));
            var edited = await edit;
            Assert.That(edited, Is.EqualTo("200").Or.EqualTo("409 ActivityCanceled"));
            var after = await ben.ReadAsync(id);
            Assert.That((after.Canceled, after.Title, after.City), Is.EqualTo(edited == "200" ? (true, "Tea", "Vienna") : (true, "Coffee by the river", "Budapest")));
            // The last mail tells which came last.
            Assert.That(await _servers.MailsAboutAsync(id), Is.EqualTo(new[] { (ben.Id, OutgoingMailKind.Canceled) }));
        }
    }

    [Test]
    public async Task Of_two_edits_the_later_one_stays_as_a_whole()
    {
        var ada = await _servers.SignUpAsync();
        var second = _servers.BrowserOf(ada.Id);
        var id = (await ada.CreateAsync()).Id;
        for (var time = 0; time < Times; time++)
        {
            Assert.That(await Task.WhenAll(ada.EditAsync(id, ActivityCalls.Form(title: "Tea", city: "Vienna")), second.EditAsync(id, ActivityCalls.Form(title: "Beer", city: "Prague"))),
                Is.All.EqualTo("200"));
            var after = await ada.ReadAsync(id);
            Assert.That((after.Title, after.City), Is.EqualTo(("Tea", "Vienna")).Or.EqualTo(("Beer", "Prague")));
        }
    }

    [Test]
    public async Task Whoever_got_in_before_the_cancel_is_mailed_about_it()
    {
        var ada = await _servers.SignUpAsync();
        for (var time = 0; time < Times; time++)
        {
            var members = await _servers.SignUpAsync(6);
            var id = (await ada.CreateAsync()).Id;
            var joins = members.Take(3).Select(m => m.JoinAsync(id)).ToArray();
            var cancel = ada.CancelAsync(id);
            joins = [.. joins, .. members.Skip(3).Select(m => m.JoinAsync(id))];
            Assert.That(await cancel, Is.EqualTo("200"));
            var answers = await Task.WhenAll(joins);
            Assert.That(answers, Is.All.EqualTo("204").Or.EqualTo("409 ActivityCanceled"));
            Assert.That(await _servers.MailsAboutAsync(id),
                Is.EquivalentTo(members.Zip(answers).Where(m => m.Second == "204").Select(m => (m.First.Id, OutgoingMailKind.Canceled))));
        }
    }

    [Test]
    public async Task Nothing_is_left_of_a_deleted_activity()
    {
        var ada = await _servers.SignUpAsync();
        var members = await _servers.SignUpAsync(6);
        foreach (var member in members.Take(3))
            await member.CreateAsync(); // others that have nothing to do with it
        for (var time = 0; time < Times; time++)
        {
            var id = (await ada.CreateAsync()).Id;
            var joins = members.Take(3).Select(m => m.JoinAsync(id)).ToArray();
            var delete = ada.DeleteAsync(id);
            joins = [.. joins, .. members.Skip(3).Select(m => m.JoinAsync(id))];
            Assert.That(await delete, Is.EqualTo("204"));
            var answers = await Task.WhenAll(joins);
            Assert.That(answers, Is.All.EqualTo("204").Or.EqualTo("404 ActivityNotFound"));
            await using var db = _servers.Open();
            Assert.That(await db.Attendances.CountAsync(a => a.ActivityId == id), Is.Zero);
            Assert.That(await _servers.MailsAboutAsync(id),
                Is.EquivalentTo(members.Zip(answers).Where(m => m.Second == "204").Select(m => (m.First.Id, OutgoingMailKind.Removed))));
        }
    }

    [Test]
    public async Task Hosts_of_different_activities_do_not_disturb_each_other()
    {
        var hosts = await _servers.SignUpAsync(8);
        var guest = await _servers.SignUpAsync();
        var activities = await Task.WhenAll(hosts.Select(h => h.CreateAsync()));
        Assert.That(await Task.WhenAll(activities.Select(a => guest.JoinAsync(a.Id))), Is.All.EqualTo("204"));
        for (var time = 0; time < 5; time++)
        {
            Assert.That(await Task.WhenAll(hosts.Zip(activities, (host, activity) => host.CancelAsync(activity.Id))), Is.All.EqualTo("200"));
            Assert.That(await Task.WhenAll(hosts.Zip(activities, (host, activity) => host.ReactivateAsync(activity.Id))), Is.All.EqualTo("200"));
        }
        await using var db = _servers.Open();
        Assert.That(await db.OutgoingMails.CountAsync(m => m.ToAccountId == guest.Id), Is.EqualTo(8));
    }

    [Test]
    public async Task No_activity_comes_twice_or_is_missing_while_others_are_added()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        // Several at the same moment, so the order inside of it counts too.
        var before = await addAsync(ada, [.. Enumerable.Range(0, 40).Select(i => i / 7)]);
        foreach (var (path, expected) in new[]
        {
            ("/api/activities?filter=Hosting", before.OrderBy(a => a.Hour)), ($"/api/members/{ada.Id}/activities?kind=Hosting", before.OrderByDescending(a => a.Hour))
        })
        {
            var (read, cursor, added) = (new List<ActivitySummaryDTO>(), (string?)null, new List<Guid>());
            do
            {
                var part = await ada.GetAsync<ActivityListDTO>($"{path}&count=7{(cursor == null ? "" : $"&cursor={cursor}")}");
                Assert.That(part.Items, Has.Count.LessThanOrEqualTo(7));
                read.AddRange(part.Items);
                cursor = part.NextCursor;
                added.AddRange((await addAsync(ada, [0, 1, 2, 3, 4, 5])).Select(a => a.Id));
            } while (cursor != null);
            Assert.That(read.Select(a => a.Id), Is.Unique);
            Assert.That(read.Select(a => a.Id).Except(added), Is.EquivalentTo(before.Select(a => a.Id)));
            Assert.That(read.Select(a => a.StartsAt), path.Contains("members") ? Is.Ordered.Descending : Is.Ordered);
            await using var db = _servers.Open();
            await db.Activities.Where(a => added.Contains(a.Id)).ExecuteDeleteAsync();
        }
        Assert.That((await ben.GetAsync<ActivityListDTO>($"/api/members/{ada.Id}/activities?kind=Hosting&count=40")).NextCursor, Is.Null, "exactly one part");
    }

    private async Task<(Guid Id, int Hour)[]> addAsync(Browser host, int[] hours)
    {
        var rows = hours.Select(hour => ActivityCalls.Row(host.Id, TwoServers.Start.UtcDateTime.AddDays(3).AddHours(hour))).ToArray();
        await using var db = _servers.Open();
        db.AddRange(rows);
        await db.SaveChangesAsync();
        return [.. rows.Zip(hours, (row, hour) => (row.Id, hour))];
    }
}
