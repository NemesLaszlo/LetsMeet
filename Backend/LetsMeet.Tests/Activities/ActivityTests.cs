using System.Net;
using System.Net.Http.Json;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Email.Models;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Activities;

/// <summary>What hosts and those who go can do, one after the other.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ActivityTests(InternalDbType type)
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
    public async Task A_new_activity_has_everything_and_its_host_goes()
    {
        var ada = await _servers.SignUpAsync();
        var response = await ada.Client.PostAsJsonAsync("/api/activities", ActivityCalls.Form(title: "  Coffee  ", description: "Bring a book.\nOr two. 📚"));
        var created = (await response.Content.ReadFromJsonAsync<ActivityDTO>(TwoServers.Json))!;
        Assert.That((response.StatusCode, response.Headers.Location!.AbsolutePath), Is.EqualTo((HttpStatusCode.Created, $"/api/activities/{created.Id}")));
        foreach (var activity in new[] { created, await ada.ReadAsync(created.Id) })
        {
            Assert.That((activity.Title, activity.City, activity.Venue), Is.EqualTo(("Coffee", "Budapest", "The café at the bridge ☕")));
            Assert.That((activity.Description, activity.Excerpt), Is.EqualTo(("Bring a book.\nOr two. 📚", "Bring a book.\nOr two. 📚")));
            Assert.That((activity.StartsAt, activity.StartsAt.Kind), Is.EqualTo((new DateTime(2027, 6, 18, 16, 0, 0), DateTimeKind.Utc)));
            Assert.That((activity.StartsAtLocal, activity.TimeZone), Is.EqualTo(("2027-06-18T18:00", "Europe/Budapest")));
            Assert.That((activity.IsHost, activity.IsGoing, activity.Canceled, activity.AttendeeCount), Is.EqualTo((true, true, false, 1)));
            Assert.That((activity.Host.Id, activity.Attendees.Single().Id), Is.EqualTo((ada.Id, ada.Id)));
        }
        var other = await (await _servers.SignUpAsync()).ReadAsync(created.Id);
        Assert.That((other.IsHost, other.IsGoing), Is.EqualTo((false, false)));
    }

    [Test]
    public async Task Input_that_makes_no_activity_is_refused()
    {
        var ada = await _servers.SignUpAsync();
        var mine = await ada.CreateAsync();
        foreach (var (form, answer) in new[]
        {
            (ActivityCalls.Form(startsAtLocal: "2027-03-28T02:30"), "400 InvalidLocalTime"), (ActivityCalls.Form(timeZone: "Nowhere/City"), "400 InvalidTimeZone"),
            (ActivityCalls.Form(startsAtLocal: "2027-01-13T10:00"), "400 StartInPast"), // now, in Budapest
            (ActivityCalls.Form(title: "Coffee\nand cake"), "400 InvalidInput"), (ActivityCalls.Form(title: "   "), "400 InvalidInput"),
            (ActivityCalls.Form(venue: "a\u0007b"), "400 InvalidInput"), (ActivityCalls.Form(description: "a\0b"), "400 InvalidInput")
        })
        {
            Assert.That(await ada.SendAsync("POST", "/api/activities", form), Is.EqualTo(answer), "a new one");
            Assert.That(await ada.EditAsync(mine.Id, form), Is.EqualTo(answer), "a change");
        }
        Assert.That(await ada.SendAsync("POST", "/api/activities", ActivityCalls.Form(startsAtLocal: "2027-01-13T10:01")), Is.EqualTo("201"));
    }

    [Test]
    public async Task The_eleventh_activity_of_a_day_has_to_wait()
    {
        var ada = await _servers.SignUpAsync();
        for (var i = 0; i < 10; i++)
        {
            await ada.CreateAsync();
            _servers.Clock.Now += TimeSpan.FromMinutes(1);
        }
        using var response = await ada.Client.PostAsJsonAsync("/api/activities", ActivityCalls.Form());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"TooManyActivities\""));
        var wait = response.Headers.RetryAfter!.Delta!.Value;
        Assert.That(wait, Is.EqualTo(TimeSpan.FromDays(1) - TimeSpan.FromMinutes(10)), "until the first one is a day old");
        Assert.That(await (await _servers.SignUpAsync()).SendAsync("POST", "/api/activities", ActivityCalls.Form()), Is.EqualTo("201"), "somebody else");
        _servers.Clock.Now += wait - TimeSpan.FromSeconds(1);
        Assert.That(await ada.SendAsync("POST", "/api/activities", ActivityCalls.Form()), Is.EqualTo("429 TooManyActivities"));
        _servers.Clock.Now += TimeSpan.FromSeconds(1);
        Assert.That(await ada.SendAsync("POST", "/api/activities", ActivityCalls.Form()), Is.EqualTo("201"));
    }

    [Test]
    public async Task Only_the_host_changes_an_activity_and_only_before_it_starts()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var moderator = await _servers.SignUpAsync("Mia", Permission.Moderator);
        var id = (await ada.CreateAsync()).Id;
        var form = ActivityCalls.Form(title: "Tea");
        foreach (var other in new[] { ben, moderator })
            Assert.That(new[] { await other.EditAsync(id, form), await other.CancelAsync(id), await other.ReactivateAsync(id) }, Is.All.EqualTo("403 NotHost"));
        Assert.That(await ben.DeleteAsync(id), Is.EqualTo("403 NotHost"));
        Assert.That(await ada.EditAsync(id, form), Is.EqualTo("200"));
        Assert.That(await ada.CancelAsync(id), Is.EqualTo("200"));
        Assert.That(await ada.EditAsync(id, ActivityCalls.Form(title: "Beer")), Is.EqualTo("409 ActivityCanceled"));
        var canceled = await ben.ReadAsync(id);
        Assert.That((canceled.Title, canceled.Canceled), Is.EqualTo(("Tea", true)));
        Assert.That(await ada.ReactivateAsync(id), Is.EqualTo("200"));
        _servers.Clock.Now = canceled.StartsAt;
        Assert.That(new[] { await ada.EditAsync(id, ActivityCalls.Form(startsAtLocal: "2027-08-01T18:00")), await ada.CancelAsync(id), await ada.ReactivateAsync(id) },
            Is.All.EqualTo("409 ActivityStarted"));
        var started = await ben.ReadAsync(id);
        Assert.That((started.Title, started.Canceled), Is.EqualTo(("Tea", false)));
    }

    [Test]
    public async Task Joining_and_leaving_twice_changes_nothing_the_second_time()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var id = (await ada.CreateAsync()).Id;
        Assert.That(new[] { await ben.LeaveAsync(id), await ben.JoinAsync(id), await ben.JoinAsync(id) }, Is.All.EqualTo("204"));
        var joined = await ben.ReadAsync(id);
        Assert.That((joined.IsGoing, joined.AttendeeCount), Is.EqualTo((true, 2)));
        Assert.That(new[] { await ben.LeaveAsync(id), await ben.LeaveAsync(id) }, Is.All.EqualTo("204"));
        var left = await ben.ReadAsync(id);
        Assert.That((left.IsGoing, left.AttendeeCount), Is.EqualTo((false, 1)));
        Assert.That(await ada.LeaveAsync(id), Is.EqualTo("409 HostCannotLeave"));
    }

    [Test]
    public async Task Who_goes_stays_through_a_cancel_and_nobody_joins_after_it_or_after_the_start()
    {
        var (ada, ben, cleo) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var activity = await ada.CreateAsync();
        await ben.JoinAsync(activity.Id);
        await ada.CancelAsync(activity.Id);
        Assert.That(await cleo.JoinAsync(activity.Id), Is.EqualTo("409 ActivityCanceled"));
        Assert.That(await ben.JoinAsync(activity.Id), Is.EqualTo("204"), "a request that is sent again");
        Assert.That((await cleo.ReadAsync(activity.Id)).AttendeeCount, Is.EqualTo(2));
        await ada.ReactivateAsync(activity.Id);
        _servers.Clock.Now = activity.StartsAt;
        Assert.That(new[] { await cleo.JoinAsync(activity.Id), await ben.LeaveAsync(activity.Id) }, Is.All.EqualTo("409 ActivityStarted"));
        Assert.That((await cleo.ReadAsync(activity.Id)).AttendeeCount, Is.EqualTo(2));
    }

    [Test]
    public async Task Everybody_else_who_goes_is_mailed_about_a_change_that_matters()
    {
        var (ada, ben, cleo, dan) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var id = (await ada.CreateAsync()).Id;
        foreach (var member in new[] { ben, cleo, dan })
            await member.JoinAsync(id);
        await dan.LeaveAsync(id);
        await ada.EditAsync(id, ActivityCalls.Form(title: "Tea", description: "Bring a cup."));
        Assert.That(await _servers.MailsAboutAsync(id), Is.Empty, "neither time nor place");
        foreach (var form in new[]
        {
            ActivityCalls.Form(startsAtLocal: "2027-06-18T19:00"), ActivityCalls.Form(startsAtLocal: "2027-06-18T19:00", city: "Vienna"),
            ActivityCalls.Form(startsAtLocal: "2027-06-18T19:00", city: "Vienna", venue: "Somewhere"),
            ActivityCalls.Form(startsAtLocal: "2027-06-18T19:00", city: "Vienna", venue: "Somewhere", timeZone: "Europe/Vienna")
        })
        {
            await clearMailsAsync(id);
            await ada.EditAsync(id, form);
            await checkMailsAsync(OutgoingMailKind.Changed);
        }
        await ada.CancelAsync(id);
        await checkMailsAsync(OutgoingMailKind.Canceled);
        await ada.ReactivateAsync(id);
        await checkMailsAsync(OutgoingMailKind.Reactivated);
        await using var db = _servers.Open();
        var mail = await db.OutgoingMails.FirstAsync(m => m.ActivityId == id);
        Assert.That((mail.Title, mail.StartsAt, mail.TimeZone), Is.EqualTo(("Coffee by the river", new DateTime(2027, 6, 18, 17, 0, 0), "Europe/Vienna")));
        Assert.That((mail.NextAttemptAt, mail.Attempts), Is.EqualTo((TwoServers.Start.UtcDateTime, 0)), "it can be sent at once");

        // A newer round takes the place of the one that still waits.
        async Task checkMailsAsync(OutgoingMailKind kind) =>
            Assert.That(await _servers.MailsAboutAsync(id), Is.EquivalentTo(new[] { (ben.Id, kind), (cleo.Id, kind) }));
    }

    [Test]
    public async Task After_ten_rounds_nobody_is_mailed_and_the_host_goes_on()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var id = (await ada.CreateAsync()).Id;
        // Rounds without anybody to mail do not count.
        await ada.CancelAsync(id);
        await ada.ReactivateAsync(id);
        await ben.JoinAsync(id);
        for (var round = 1; round <= 10; round++)
        {
            await clearMailsAsync(id);
            await (round % 2 == 1 ? ada.CancelAsync(id) : ada.ReactivateAsync(id));
            Assert.That(await _servers.MailsAboutAsync(id), Has.Length.EqualTo(1), $"round {round}");
        }
        await clearMailsAsync(id);
        Assert.That(new[] { await ada.CancelAsync(id), await ada.ReactivateAsync(id), await ada.EditAsync(id, ActivityCalls.Form(city: "Vienna")) }, Is.All.EqualTo("200"));
        Assert.That(await _servers.MailsAboutAsync(id), Is.Empty);
        Assert.That((await ben.ReadAsync(id)).City, Is.EqualTo("Vienna"));
    }

    [Test]
    public async Task Deleting_mails_only_those_who_still_expect_it()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var (upcoming, canceled, past) = (await createAsync(), await createAsync(), await createAsync());
        await ada.CancelAsync(canceled.Id);
        await clearMailsAsync(canceled.Id);
        Assert.That(await ada.DeleteAsync(upcoming.Id), Is.EqualTo("204"));
        Assert.That(await ada.DeleteAsync(canceled.Id), Is.EqualTo("204"));
        _servers.Clock.Now = past.StartsAt;
        Assert.That(await ada.DeleteAsync(past.Id), Is.EqualTo("204"));
        Assert.That(await _servers.MailsAboutAsync(upcoming.Id), Is.EqualTo(new[] { (ben.Id, OutgoingMailKind.Removed) }));
        Assert.That(await _servers.MailsAboutAsync(canceled.Id), Is.Empty);
        Assert.That(await _servers.MailsAboutAsync(past.Id), Is.Empty);
        await using var db = _servers.Open();
        Assert.That(await db.Attendances.CountAsync(a => a.MemberId == ben.Id), Is.Zero);
        Assert.That(new[] { await ada.DeleteAsync(past.Id), await ben.JoinAsync(past.Id), await ben.LeaveAsync(past.Id), await ada.CancelAsync(past.Id) },
            Is.All.EqualTo("404 ActivityNotFound"));

        async Task<ActivityDTO> createAsync()
        {
            var activity = await ada.CreateAsync();
            await ben.JoinAsync(activity.Id);
            return activity;
        }
    }

    [TestCase(Permission.Moderator)]
    [TestCase(Permission.SuperAdmin)]
    public async Task A_moderator_deletes_the_activity_of_somebody_else_and_the_host_is_mailed_too(Permission permission)
    {
        var (ada, ben, mia) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync("Mia", permission));
        var id = (await ada.CreateAsync()).Id;
        await ben.JoinAsync(id);
        await mia.JoinAsync(id);
        Assert.That(await mia.DeleteAsync(id), Is.EqualTo("204"));
        Assert.That(await _servers.MailsAboutAsync(id), Is.EquivalentTo(new[] { (ada.Id, OutgoingMailKind.Removed), (ben.Id, OutgoingMailKind.Removed) }));
    }

    [Test]
    public async Task The_activity_of_a_disabled_host_is_gone_for_everybody()
    {
        var (ada, ben, mia) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync("Mia", Permission.Moderator));
        var id = (await ada.CreateAsync()).Id;
        await ben.JoinAsync(id);
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, ada.Id);
        Assert.That(new[]
        {
            await ben.SendAsync("GET", $"/api/activities/{id}"), await ben.SendAsync("GET", $"/api/activities/{id}/attendees"), await ben.JoinAsync(id),
            await ben.LeaveAsync(id), await ada.EditAsync(id, ActivityCalls.Form()), await ada.CancelAsync(id), await mia.DeleteAsync(id)
        }, Is.All.EqualTo("404 ActivityNotFound"));
        Assert.That(await _servers.MailsAboutAsync(id), Is.Empty);
    }

    [Test]
    public async Task An_account_that_is_gone_can_store_nothing_more()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var id = (await ada.CreateAsync()).Id;
        await using var db = _servers.Open();
        await TestAccounts.DeleteAsync(db, ben.Id);
        Assert.That(await ben.JoinAsync(id), Is.EqualTo("401 LoginRequired"));
        Assert.That(await ben.SendAsync("POST", "/api/activities", ActivityCalls.Form()), Is.EqualTo("401 LoginRequired"));
        Assert.That(await db.Attendances.AnyAsync(a => a.MemberId == ben.Id) || await db.Activities.AnyAsync(a => a.HostId == ben.Id), Is.False);
    }

    private async Task clearMailsAsync(Guid activityId)
    {
        await using var db = _servers.Open();
        await db.OutgoingMails.Where(m => m.ActivityId == activityId).ExecuteDeleteAsync();
    }
}
