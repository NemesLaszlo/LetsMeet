using CommonLibraries;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Tests.Infrastructure;

namespace LetsMeet.Tests.Activities;

/// <summary>What the lists show, to whom.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ActivityListTests(InternalDbType type)
{
    private static readonly DateTime now = TwoServers.Start.UtcDateTime;

    private TwoServers _servers = null!;
    private Browser _ada = null!, _ben = null!, _cleo = null!, _off = null!;
    private Activity _past = null!, _soon = null!, _later = null!, _bens = null!, _hidden = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        _servers = await TwoServers.StartAsync(type);
        (_ada, _ben, _cleo, _off) = (await _servers.SignUpAsync(), await _servers.SignUpAsync("Ben"), await _servers.SignUpAsync("Cleo"), await _servers.SignUpAsync("Off"));
        (_past, _soon, _later) = (ActivityCalls.Row(_ada.Id, now.AddDays(-2)), ActivityCalls.Row(_ada.Id, now.AddDays(1)), ActivityCalls.Row(_ada.Id, now.AddDays(9)));
        (_bens, _hidden) = (ActivityCalls.Row(_ben.Id, now.AddDays(2)), ActivityCalls.Row(_off.Id, now.AddDays(3)));
        _soon.Description = new string('a', 149) + "🎈 and more";
        await using var db = _servers.Open();
        db.AddRange(_past, _soon, _later, _bens, _hidden);
        db.AddRange(new[] { _past, _soon, _later, _bens, _hidden }.Select(a => goes(a, a.HostId, 0)));
        db.AddRange(goes(_past, _ben.Id, 1), goes(_soon, _ben.Id, 1), goes(_soon, _off.Id, 2), goes(_bens, _ada.Id, 1), goes(_hidden, _ada.Id, 1));
        db.Add(new Follow { FollowerId = _ada.Id, FollowedId = _ben.Id, CreatedAt = now });
        await db.SaveChangesAsync();
        await TestAccounts.DisableAsync(db, _off.Id);
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
    }

    [Test]
    public async Task The_list_begins_now_and_leaves_out_what_a_disabled_host_has()
    {
        Assert.That(await listAsync("/api/activities"), Is.EqualTo(new[] { _soon.Id, _bens.Id, _later.Id }));
        Assert.That(await listAsync("/api/activities?filter=Going"), Is.EqualTo(new[] { _soon.Id, _bens.Id, _later.Id }));
        Assert.That(await listAsync("/api/activities?filter=Hosting"), Is.EqualTo(new[] { _soon.Id, _later.Id }));
        Assert.That(await listAsync($"/api/activities?from={Uri.EscapeDataString($"{new DateTimeOffset(now.AddDays(-3)).ToOffset(TimeSpan.FromHours(9)):O}")}"),
            Is.EqualTo(new[] { _past.Id, _soon.Id, _bens.Id, _later.Id }), "another day, chosen in Tokyo");
        Assert.That(await listAsync($"/api/activities?from={_later.StartsAt:O}"), Is.EqualTo(new[] { _later.Id }));
    }

    [Test]
    public async Task The_page_of_a_member_shows_what_is_ahead_and_what_was()
    {
        Assert.That(await listAsync($"/api/members/{_ben.Id}/activities"), Is.EqualTo(new[] { _soon.Id, _bens.Id }));
        Assert.That(await listAsync($"/api/members/{_ben.Id}/activities?kind=Past"), Is.EqualTo(new[] { _past.Id }));
        Assert.That(await listAsync($"/api/members/{_ada.Id}/activities?kind=Hosting"), Is.EqualTo(new[] { _later.Id, _soon.Id, _past.Id }));
        Assert.That(await listAsync($"/api/members/{_cleo.Id}/activities"), Is.Empty);
        Assert.That(await _ada.SendAsync("GET", $"/api/members/{_off.Id}/activities"), Is.EqualTo("404 MemberNotFound"));
        Assert.That(await _ada.SendAsync("GET", $"/api/members/{Guid.NewGuid()}/activities"), Is.EqualTo("404 MemberNotFound"));
    }

    [Test]
    public async Task A_row_has_what_a_card_needs()
    {
        var row = (await _ben.GetAsync<ActivityListDTO>("/api/activities")).Items[0];
        Assert.That((row.Id, row.IsGoing, row.IsHost, row.Host.DisplayName), Is.EqualTo((_soon.Id, true, false, "Ada")));
        Assert.That((row.AttendeeCount, string.Join(", ", row.Attendees.Select(a => a.DisplayName))), Is.EqualTo((2, "Ada, Ben")), "without the disabled account");
        Assert.That(row.Excerpt, Is.EqualTo(new string('a', 149)), "no half emoji");
        Assert.That((await _ben.ReadAsync(_soon.Id)).Description, Is.EqualTo(_soon.Description));
    }

    [Test]
    public async Task The_first_five_and_the_pages_of_all_begin_with_the_host()
    {
        var host = await _servers.SignUpAsync("Host");
        var members = await _servers.SignUpAsync(7);
        var activity = ActivityCalls.Row(host.Id, now.AddYears(1));
        await using (var db = _servers.Open())
        {
            // The clock of the server that took the first ones was behind, so they came "before" the host.
            db.AddRange(activity, goes(activity, host.Id, 0));
            db.AddRange(members.Select((m, i) => goes(activity, m.Id, i - 6)));
            await db.SaveChangesAsync();
        }
        var expected = members.Select(m => m.Id).Prepend(host.Id).ToArray();
        var row = await _ada.ReadAsync(activity.Id);
        Assert.That(row.AttendeeCount, Is.EqualTo(8));
        Assert.That(row.Attendees.Select(a => a.Id), Is.EqualTo(expected[..5]));
        var pages = new List<AttendeeDTO>();
        for (var offset = 0; offset < 9; offset += 3)
        {
            var page = await _ada.GetAsync<PaginationDTO<AttendeeDTO>>($"/api/activities/{activity.Id}/attendees?count=3&offset={offset}");
            Assert.That(page.TotalItemCount, Is.EqualTo(8));
            pages.AddRange(page.Items);
        }
        Assert.That(pages.Select(a => a.Id), Is.EqualTo(expected));
        Assert.That(pages.Select(a => a.IsHost), Is.EqualTo(expected.Select(id => id == host.Id)));
    }

    [Test]
    public async Task The_attendees_tell_whom_the_reader_follows()
    {
        var page = await _ada.GetAsync<PaginationDTO<AttendeeDTO>>($"/api/activities/{_soon.Id}/attendees");
        Assert.That(page.TotalItemCount, Is.EqualTo(2), "without the disabled account");
        Assert.That(page.Items.Select(a => (a.Id, a.IsHost, a.IsFollowing)), Is.EqualTo(new[] { (_ada.Id, true, false), (_ben.Id, false, true) }));
    }

    [TestCase("x")]
    [TestCase("1_2")]
    [TestCase("-1_0193f00000007000800000000000000a")]
    [TestCase("9223372036854775807_0193f00000007000800000000000000a")]
    public async Task A_cursor_of_somebody_elses_making_is_refused(string cursor) =>
        Assert.That(await _ada.SendAsync("GET", $"/api/activities?cursor={cursor}"), Is.EqualTo("400 InvalidInput"));

    private async Task<Guid[]> listAsync(string path) => [.. (await _ada.GetAsync<ActivityListDTO>(path)).Items.Select(a => a.Id)
        .Where(id => new[] { _past.Id, _soon.Id, _later.Id, _bens.Id, _hidden.Id }.Contains(id))];

    private static Attendance goes(Activity activity, Guid memberId, int minute) =>
        new() { ActivityId = activity.Id, MemberId = memberId, CreatedAt = now.AddDays(-5).AddMinutes(minute) };
}
