using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Members;

/// <summary>The pages of the members.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class MemberTests(InternalDbType type)
{
    private const string Me = "/api/members/me";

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
    public async Task An_account_is_a_full_member_without_a_row()
    {
        var (ada, ben) = (await _servers.SignUpAsync("Ada"), await _servers.SignUpAsync("Ben"));
        var page = await ben.GetAsync<MemberDTO>($"/api/members/{ada.Id}");
        Assert.That((page.Id, page.DisplayName, page.MainPhotoId, page.Bio), Is.EqualTo((ada.Id, "Ada", (Guid?)null, "")));
        Assert.That((page.Photos.Count, page.FollowerCount, page.FollowingCount, page.IsFollowing), Is.EqualTo((0, 0, 0, false)));
        var own = await ada.GetAsync<OwnMemberDTO>(Me);
        Assert.That((own.Id, own.UserName, own.Bio, own.NotifyByEmail), Is.EqualTo((ada.Id, page.UserName, "", true)));
        await using var db = _servers.Open();
        Assert.That(await db.Members.AnyAsync(m => m.Id == ada.Id || m.Id == ben.Id), Is.False, "reading stores nothing");
    }

    [Test]
    public async Task The_first_change_and_every_later_one_are_kept()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        foreach (var (bio, notify, stored) in new[]
        {
            ("  I like cheese 🧀\nand long walks.  ", false, "I like cheese 🧀\nand long walks."), ("Tea", true, "Tea"), ("Tea", true, "Tea"), ("   ", true, ""),
            (new string('é', 1000), false, new string('é', 1000))
        })
        {
            Assert.That(await ada.SendAsync("PUT", Me, new { bio, notifyByEmail = notify }), Is.EqualTo("200"));
            var own = await ada.GetAsync<OwnMemberDTO>(Me);
            Assert.That((own.Bio, own.NotifyByEmail), Is.EqualTo((stored, notify)));
            Assert.That((await ben.GetAsync<MemberDTO>($"/api/members/{ada.Id}")).Bio, Is.EqualTo(stored));
        }
    }

    [Test]
    public async Task Input_that_makes_no_page_is_refused_and_changes_nothing()
    {
        var ada = await _servers.SignUpAsync();
        Assert.That(await ada.SendAsync("PUT", Me, new { bio = "Tea", notifyByEmail = false }), Is.EqualTo("200"));
        foreach (var body in new object[]
        {
            new { bio = new string('a', 1001), notifyByEmail = true }, new { bio = "a\0b", notifyByEmail = true }, new { bio = (string?)null, notifyByEmail = true },
            new { bio = "Beer" }, new { notifyByEmail = true }
        })
            Assert.That(await ada.SendAsync("PUT", Me, body), Is.EqualTo("400 InvalidInput"), $"{body}");
        var own = await ada.GetAsync<OwnMemberDTO>(Me);
        Assert.That((own.Bio, own.NotifyByEmail), Is.EqualTo(("Tea", false)));
    }

    [Test]
    public async Task Nobody_else_sees_the_mail_switch()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        Assert.That(await ada.Client.GetStringAsync(Me), Does.Contain("notifyByEmail"));
        foreach (var reader in new[] { ada, ben })
            Assert.That(await reader.Client.GetStringAsync($"/api/members/{ada.Id}"), Does.Contain("bio").And.Not.Contain("notifyByEmail"));
    }

    [Test]
    public async Task The_main_photo_comes_first_and_then_the_newest()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var photos = Enumerable.Range(0, 4).Select(day =>
            new Photo { MemberId = ada.Id, Width = 640, Height = 480 + day, CreatedAt = TwoServers.Start.UtcDateTime.AddDays(day) }).ToArray();
        await using var db = _servers.Open();
        db.AddRange(photos);
        db.Add(new Photo { MemberId = ben.Id, Width = 1, Height = 1, CreatedAt = TwoServers.Start.UtcDateTime });
        await db.SaveChangesAsync();
        Assert.That(await shownAsync(), Is.EqualTo(new[] { (483, false), (482, false), (481, false), (480, false) }), "without a main photo");
        db.Add(new Member { Id = ada.Id, MainPhotoId = photos[1].Id });
        await db.SaveChangesAsync();
        Assert.That(await shownAsync(), Is.EqualTo(new[] { (481, true), (483, false), (482, false), (480, false) }));
        Assert.That((await ben.GetAsync<MemberDTO>($"/api/members/{ada.Id}")).MainPhotoId, Is.EqualTo(photos[1].Id));

        async Task<IEnumerable<(int Height, bool IsMain)>> shownAsync() =>
            (await ben.GetAsync<MemberDTO>($"/api/members/{ada.Id}")).Photos.Select(p => (p.Height, p.IsMain));
    }

    [Test]
    public async Task Changes_at_the_same_moment_make_one_row_and_the_last_one_stays_as_a_whole()
    {
        for (var time = 0; time < 8; time++)
        {
            var ada = await _servers.SignUpAsync();
            var second = _servers.BrowserOf(ada.Id);
            var saves = Enumerable.Range(0, 6).Select(i => (i % 2 == 0 ? ada : second).SendAsync("PUT", Me, new { bio = $"Bio {i}", notifyByEmail = i % 2 == 0 }));
            Assert.That(await Task.WhenAll(saves), Is.All.EqualTo("200"));
            await using var db = _servers.Open();
            var row = await db.Members.SingleAsync(m => m.Id == ada.Id);
            Assert.That(row.Bio, Does.Match("^Bio [0-5]$"));
            Assert.That(row.NotifyByEmail, Is.EqualTo((row.Bio[^1] - '0') % 2 == 0));
        }
    }

    [Test]
    public async Task A_member_who_is_not_there_or_disabled_has_no_page()
    {
        var (ada, cleo) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        Assert.That(await cleo.SendAsync("PUT", Me, new { bio = "Tea", notifyByEmail = true }), Is.EqualTo("200"));
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, cleo.Id);
        foreach (var id in new[] { cleo.Id, Guid.NewGuid() })
            Assert.That(await ada.SendAsync("GET", $"/api/members/{id}"), Is.EqualTo("404 MemberNotFound"));
        Assert.That(await cleo.SendAsync("GET", Me), Is.EqualTo("401 LoginRequired"));
    }

    [Test]
    public async Task An_account_that_is_gone_stores_nothing_more()
    {
        var ada = await _servers.SignUpAsync();
        await using var db = _servers.Open();
        await TestAccounts.DeleteAsync(db, ada.Id);
        Assert.That(await ada.SendAsync("PUT", Me, new { bio = "Tea", notifyByEmail = true }), Is.EqualTo("401 LoginRequired"));
        Assert.That(await db.Members.AnyAsync(m => m.Id == ada.Id), Is.False);
    }
}
