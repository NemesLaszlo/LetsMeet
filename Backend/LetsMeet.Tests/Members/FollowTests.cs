using CommonLibraries;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Services.Members.Models.Follows.DTOs;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Members;

/// <summary>Who follows whom.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class FollowTests(InternalDbType type)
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
    public async Task Following_and_unfollowing_twice_changes_nothing_the_second_time()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        for (var time = 0; time < 2; time++)
            Assert.That(await followAsync(ben, ada.Id), Is.EqualTo("204"));
        Assert.That(await countsAsync(ben, ada.Id), Is.EqualTo((1, 0, true)));
        Assert.That(await countsAsync(ada, ada.Id), Is.EqualTo((1, 0, false)), "whether the reader follows");
        Assert.That(await countsAsync(ada, ben.Id), Is.EqualTo((0, 1, false)), "it has a direction");
        for (var time = 0; time < 2; time++)
            Assert.That(await unfollowAsync(ben, ada.Id), Is.EqualTo("204"));
        Assert.That(await countsAsync(ben, ada.Id), Is.EqualTo((0, 0, false)));
    }

    [Test]
    public async Task Unfollowing_takes_away_nothing_of_others()
    {
        var (ada, ben, cleo) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        foreach (var (who, whom) in new[] { (ada, ben), (ben, ada), (cleo, ada), (ben, cleo) })
            await followAsync(who, whom.Id);
        Assert.That(await unfollowAsync(ben, ada.Id), Is.EqualTo("204"));
        await using var db = _servers.Open();
        var ids = new[] { ada.Id, ben.Id, cleo.Id };
        Assert.That((await db.Follows.Where(f => ids.Contains(f.FollowerId)).ToListAsync()).Select(f => (f.FollowerId, f.FollowedId)),
            Is.EquivalentTo(new[] { (ada.Id, ben.Id), (cleo.Id, ada.Id), (ben.Id, cleo.Id) }));
    }

    [Test]
    public async Task Nobody_follows_themselves_or_somebody_who_is_not_there()
    {
        var ada = await _servers.SignUpAsync();
        foreach (var method in new[] { "PUT", "DELETE" })
        {
            Assert.That(await ada.SendAsync(method, $"/api/members/{ada.Id}/follow"), Is.EqualTo("400 CannotFollowSelf"));
            Assert.That(await ada.SendAsync(method, $"/api/members/{Guid.NewGuid()}/follow"), Is.EqualTo("404 MemberNotFound"));
        }
    }

    [Test]
    public async Task The_lists_have_the_newest_first_in_pages_and_say_whom_the_reader_follows()
    {
        var ada = await _servers.SignUpAsync();
        var members = await _servers.SignUpAsync(7);
        await using var db = _servers.Open();
        // Two at a time at the same moment, so the order inside of it counts too.
        foreach (var (member, i) in members.Select((m, i) => (m, i)))
        {
            var at = TwoServers.Start.UtcDateTime.AddMinutes(i / 2);
            db.AddRange(new Follow { FollowerId = member.Id, FollowedId = ada.Id, CreatedAt = at }, new Follow { FollowerId = ada.Id, FollowedId = member.Id, CreatedAt = at });
        }
        await db.SaveChangesAsync();
        var reader = members[0];
        await followAsync(reader, members[3].Id);
        await followAsync(reader, members[6].Id);
        foreach (var list in new[] { "followers", "following" })
        {
            var read = new List<FollowedMemberDTO>();
            for (var offset = 0; offset < 9; offset += 3)
            {
                var page = await reader.GetAsync<PaginationDTO<FollowedMemberDTO>>($"/api/members/{ada.Id}/{list}?count=3&offset={offset}");
                Assert.That(page.TotalItemCount, Is.EqualTo(7));
                read.AddRange(page.Items);
            }
            var place = members.Select((m, i) => (m.Id, i)).ToDictionary(m => m.Id, m => m.i);
            Assert.That(read.Select(m => m.Id), Is.EquivalentTo(members.Select(m => m.Id)), list);
            Assert.That(read.Select(m => place[m.Id] / 2), Is.Ordered.Descending, list);
            Assert.That(read.Where(m => m.IsFollowing).Select(m => m.Id), Is.EquivalentTo(new[] { members[3].Id, members[6].Id }), list);
        }
    }

    [Test]
    public async Task A_disabled_account_is_missing_in_every_list_and_count()
    {
        var (ada, ben, cleo) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        foreach (var (who, whom) in new[] { (ben, ada), (cleo, ada), (ada, ben), (ada, cleo) })
            await followAsync(who, whom.Id);
        Assert.That(await countsAsync(ada, ada.Id), Is.EqualTo((2, 2, false)));
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, cleo.Id);
        Assert.That(await countsAsync(ada, ada.Id), Is.EqualTo((1, 1, false)));
        foreach (var list in new[] { "followers", "following" })
        {
            var page = await ada.GetAsync<PaginationDTO<FollowedMemberDTO>>($"/api/members/{ada.Id}/{list}");
            Assert.That((page.TotalItemCount, page.Items.Single().Id), Is.EqualTo((1, ben.Id)), list);
            Assert.That(await ada.SendAsync("GET", $"/api/members/{cleo.Id}/{list}"), Is.EqualTo("404 MemberNotFound"));
        }
        foreach (var method in new[] { "PUT", "DELETE" })
            Assert.That(await ben.SendAsync(method, $"/api/members/{cleo.Id}/follow"), Is.EqualTo("404 MemberNotFound"));
    }

    [Test]
    public async Task Following_several_times_at_once_gives_one_row()
    {
        var ada = await _servers.SignUpAsync();
        for (var time = 0; time < Times; time++)
        {
            var ben = await _servers.SignUpAsync();
            var second = _servers.BrowserOf(ben.Id);
            Assert.That(await Task.WhenAll(Enumerable.Range(0, 6).Select(i => followAsync(i % 2 == 0 ? ben : second, ada.Id))), Is.All.EqualTo("204"));
            await using var db = _servers.Open();
            Assert.That(await db.Follows.CountAsync(f => f.FollowerId == ben.Id), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Quick_clicks_in_both_directions_never_fail()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var second = _servers.BrowserOf(ben.Id);
        for (var time = 0; time < Times; time++)
        {
            var clicks = Enumerable.Range(0, 8).Select(i => i % 2 == 0 ? followAsync(ben, ada.Id) : unfollowAsync(second, ada.Id));
            Assert.That(await Task.WhenAll(clicks), Is.All.EqualTo("204"));
        }
    }

    [Test]
    public async Task An_account_that_is_gone_follows_nobody()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        await using var db = _servers.Open();
        await TestAccounts.DeleteAsync(db, ben.Id);
        Assert.That(await followAsync(ben, ada.Id), Is.EqualTo("401 LoginRequired"));
        Assert.That(await followAsync(ada, ben.Id), Is.EqualTo("404 MemberNotFound"));
        Assert.That(await db.Follows.AnyAsync(f => f.FollowerId == ben.Id || f.FollowedId == ben.Id), Is.False);
    }

    private static Task<string> followAsync(Browser who, Guid whom) => who.SendAsync("PUT", $"/api/members/{whom}/follow");

    private static Task<string> unfollowAsync(Browser who, Guid whom) => who.SendAsync("DELETE", $"/api/members/{whom}/follow");

    private static async Task<(int Followers, int Following, bool IsFollowing)> countsAsync(Browser reader, Guid id)
    {
        var page = await reader.GetAsync<MemberDTO>($"/api/members/{id}");
        return (page.FollowerCount, page.FollowingCount, page.IsFollowing);
    }
}
