using CommonLibraries;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Comments;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Photos;
using Microsoft.AspNetCore.Http.Connections;

namespace LetsMeet.Tests.Moderation;

/// <summary>What moderators see and do.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ModerationTests(InternalDbType type)
{
    private readonly TempFolder _files = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await PhotoCalls.StartAsync(type, _files);

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
        _files.Dispose();
    }

    [Test]
    public async Task The_oldest_open_report_comes_first()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var before = (await moderator.GetAsync<ModerationSummaryDTO>("/api/moderation/summary")).OpenReports;
        var ids = new List<Guid>();
        foreach (var kind in ModerationCalls.AllKinds)
        {
            ids.Add((await ben.ReportAsync(kind, await ada.MakeAsync(kind))).Id);
            _servers.Clock.Now += TimeSpan.FromSeconds(1);
        }
        Assert.That(await moderator.CloseAsync(ids[1], ReportResolution.Dismissed), Is.EqualTo("204"));
        Assert.That((await moderator.GetAsync<ModerationSummaryDTO>("/api/moderation/summary")).OpenReports, Is.EqualTo(before + 3));

        var open = await listAsync("?count=50");
        Assert.That(open.Items.Where(r => ids.Contains(r.Id)).Select(r => (r.Id, r.Kind, r.State, r.ReportedMember!.Id)),
            Is.EqualTo(new[] { 0, 2, 3 }.Select(i => (ids[i], ModerationCalls.AllKinds[i], ReportState.Open, ada.Id))));
        Assert.That(open.TotalItemCount, Is.EqualTo(before + 3));
        var last = await listAsync($"?state=Open&count=2&offset={before + 1}");
        Assert.That(last.Items.Select(r => r.Id), Is.EqualTo(new[] { ids[2], ids[3] }));
        Assert.That((await listAsync("?state=Closed&count=50")).Items.Select(r => r.Id), Does.Contain(ids[1]).And.Not.Contain(ids[0]));

        Task<PaginationDTO<ReportSummaryDTO>> listAsync(string query) => moderator.GetAsync<PaginationDTO<ReportSummaryDTO>>($"/api/moderation/reports{query}");
    }

    [Test]
    public async Task A_report_shows_what_the_thing_says_now()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync("Ben"), await _servers.SignUpModeratorAsync());
        var activity = await ada.CreateAsync();
        var comment = (await ada.StoreAsync(activity.Id, "<b>Rude</b>")).Comment;
        var photo = await ada.AddPhotoAsync();
        var member = await _servers.SignUpAsync("Cem");
        var ofActivity = (await ben.ReportAsync(ReportKind.Activity, activity.Id, "The title!")).Id;
        await ada.EditAsync(activity.Id, ActivityCalls.Form(title: "Tea", description: "Better now."));
        await ada.SendAsync("PUT", "/api/members/me", new { bio = "I am Ada", notifyByEmail = true });

        var report = await moderator.ReadReportAsync(ofActivity);
        Assert.That((report.Kind, report.Reason, report.Text, report.State, report.Resolution, report.ClosedAt),
            Is.EqualTo((ReportKind.Activity, ReportReason.Harassment, "The title!", ReportState.Open, ReportResolution.None, (DateTime?)null)));
        Assert.That((report.Reporter!.Id, report.Reporter.DisplayName, report.ReportedMember!.Id, report.TargetId), Is.EqualTo((ben.Id, "Ben", ada.Id, activity.Id)));
        Assert.That(partsOf(report.Target), Is.EqualTo(("Tea", "Better now.", (Guid?)activity.Id, (Guid?)null)));
        Assert.That(partsOf(await targetAsync(ReportKind.Comment, comment.Id)), Is.EqualTo(("Tea", "<b>Rude</b>", (Guid?)activity.Id, (Guid?)null)));
        Assert.That(partsOf(await targetAsync(ReportKind.Photo, photo.Id)), Is.EqualTo(((string?)null, (string?)null, (Guid?)null, (Guid?)photo.Id)));
        Assert.That(partsOf(await targetAsync(ReportKind.Member, ada.Id)), Is.EqualTo(((string?)null, "I am Ada", (Guid?)null, (Guid?)null)));
        Assert.That(partsOf(await targetAsync(ReportKind.Member, member.Id)), Is.EqualTo(((string?)null, "", (Guid?)null, (Guid?)null)), "who has never changed anything");

        async Task<ReportTargetDTO?> targetAsync(ReportKind kind, Guid id) => (await moderator.ReadReportAsync((await ben.ReportAsync(kind, id)).Id)).Target;
    }

    [Test]
    public async Task What_the_owner_deleted_is_gone_from_the_report_and_can_still_be_settled()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var (activity, comment, photo) = (await ada.CreateAsync(), (await ada.StoreAsync((await ben.CreateAsync()).Id, "Secret")).Comment, await ada.AddPhotoAsync());
        Guid[] reports = [(await ben.ReportAsync(ReportKind.Activity, activity.Id)).Id, (await ben.ReportAsync(ReportKind.Comment, comment.Id)).Id,
            (await ben.ReportAsync(ReportKind.Photo, photo.Id)).Id];
        Assert.That(await ada.DeleteAsync(activity.Id), Is.EqualTo("204"));
        Assert.That(await ada.RemoveAsync(comment.ActivityId, comment.Id), Is.EqualTo("204"));
        Assert.That(await ada.DeletePhotoAsync(photo.Id), Is.EqualTo("204"));
        foreach (var id in reports)
        {
            var report = await moderator.ReadReportAsync(id);
            Assert.That(report.Target, Is.Null, $"{report.Kind}");
            Assert.That(report.ReportedMember!.Id, Is.EqualTo(ada.Id));
            Assert.That(await moderator.CloseAsync(id, ReportResolution.Removed), Is.EqualTo("204"));
            Assert.That((await moderator.ReadReportAsync(id)).State, Is.EqualTo(ReportState.Closed));
        }
    }

    [Test]
    public async Task What_a_disabled_member_wrote_is_there_for_the_moderators_without_links()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        await ada.SendAsync("PUT", "/api/members/me", new { bio = "I am Ada", notifyByEmail = true });
        var reports = new List<Guid>();
        foreach (var kind in ModerationCalls.AllKinds)
            reports.Add((await ben.ReportAsync(kind, await ada.MakeAsync(kind))).Id);
        await using (var db = _servers.Open())
        {
            await TestAccounts.DisableAsync(db, ada.Id);
            await TestAccounts.DisableAsync(db, ben.Id);
        }
        var texts = new List<string?>();
        foreach (var id in reports)
        {
            var report = await moderator.ReadReportAsync(id);
            Assert.That((report.ReportedMember, report.Reporter), Is.EqualTo(((object?)null, (object?)null)));
            Assert.That((report.Target!.ActivityId, report.Target.PhotoId), Is.EqualTo(((Guid?)null, (Guid?)null)), "nobody can open it");
            texts.Add(report.Target.Text);
        }
        Assert.That(texts, Is.EqualTo(new[] { "Bring a book.", "Nobody wants to read this", null, "I am Ada" }));
        Assert.That(await moderator.CloseAsync(reports[0], ReportResolution.Removed), Is.EqualTo("204"));
        Assert.That((await moderator.ReadReportAsync(reports[0])).Target, Is.Null);
    }

    [Test]
    public async Task Removing_an_activity_mails_those_who_go_and_settles_every_report_about_it()
    {
        var (ada, ben, cem, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var (activity, other) = (await ada.CreateAsync(), await ada.CreateAsync());
        await cem.JoinAsync(activity.Id);
        await moderator.JoinAsync(activity.Id);
        var first = (await ben.ReportAsync(ReportKind.Activity, activity.Id)).Id;
        await cem.ReportAsync(ReportKind.Activity, activity.Id);
        await ben.ReportAsync(ReportKind.Activity, other.Id);

        Assert.That(await moderator.CloseAsync(first, ReportResolution.Removed), Is.EqualTo("204"));
        Assert.That(await ada.SendAsync("GET", $"/api/activities/{activity.Id}"), Is.EqualTo("404 ActivityNotFound"));
        Assert.That(await _servers.MailsAboutAsync(activity.Id),
            Is.EquivalentTo(new[] { (ada.Id, OutgoingMailKind.Removed), (cem.Id, OutgoingMailKind.Removed) }), "the host too, but not who did it");
        var closed = await _servers.ReportsAboutAsync(activity.Id);
        Assert.That(closed, Has.Length.EqualTo(2));
        Assert.That(closed.Select(r => (r.State, r.Resolution, r.ClosedById, r.ClosedAt)),
            Is.All.EqualTo((ReportState.Closed, ReportResolution.Removed, (Guid?)moderator.Id, (DateTime?)_servers.Clock.Now.UtcDateTime)));
        Assert.That((await _servers.ReportsAboutAsync(other.Id)).Single().State, Is.EqualTo(ReportState.Open), "a report about something else");
        Assert.That((await ada.ReadAsync(other.Id)).Title, Is.EqualTo("Coffee by the river"));
    }

    [Test]
    public async Task Removing_a_comment_tells_the_open_pages()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        // Without Redis a page hears only from its own server.
        var moderator = _servers.BrowserAt(0, (await _servers.SignUpModeratorAsync()).Id, Permission.Moderator);
        var activity = await ben.CreateAsync();
        var comment = (await ada.StoreAsync(activity.Id, "Rude")).Comment;
        var report = (await ben.ReportAsync(ReportKind.Comment, comment.Id)).Id;
        await using var page = await LivePage.OpenAsync(_servers.BrowserAt(0, ben.Id), HttpTransportType.WebSockets, activity.Id);
        Assert.That(await moderator.CloseAsync(report, ReportResolution.Removed), Is.EqualTo("204"));
        Assert.That((await ben.ListAsync(activity.Id)).Items, Is.Empty);
        Assert.That((await ben.ChangesAsync(activity.Id, comment.Sequence)).RemovedIds, Is.EqualTo(new[] { comment.Id }));
        for (var i = 0; i < 1000 && page.Removed.IsEmpty; i++)
            await Task.Delay(20);
        Assert.That(page.Removed.Select(c => c.CommentId), Is.EqualTo(new[] { comment.Id }));
        Assert.That((await _servers.ReportsAboutAsync(comment.Id)).Single().State, Is.EqualTo(ReportState.Closed));
    }

    [Test]
    public async Task Removing_a_photo_deletes_its_files()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var (first, second) = (await ada.AddPhotoAsync(), await ada.AddPhotoAsync());
        var report = (await ben.ReportAsync(ReportKind.Photo, first.Id)).Id;
        Assert.That(await moderator.CloseAsync(report, ReportResolution.Removed), Is.EqualTo("204"));
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (second.Id, true) }), "the other one is the main photo now");
        Assert.That(_files.FilesOf(ada.Id), Has.Length.EqualTo(2).And.All.StartsWith($"{second.Id}/"));
    }

    [TestCase(ReportResolution.Dismissed)]
    [TestCase(ReportResolution.Handled)]
    public async Task A_report_is_settled_once(ReportResolution resolution)
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var activity = await ada.CreateAsync();
        var id = (await ben.ReportAsync(ReportKind.Activity, activity.Id)).Id;
        Assert.That(await moderator.CloseAsync(id, resolution), Is.EqualTo("204"));
        var closed = await moderator.ReadReportAsync(id);
        Assert.That((closed.State, closed.Resolution, closed.ClosedAt), Is.EqualTo((ReportState.Closed, resolution, (DateTime?)_servers.Clock.Now.UtcDateTime)));
        Assert.That(await moderator.CloseAsync(id, ReportResolution.Removed), Is.EqualTo("409 ReportAlreadyClosed"));
        Assert.That((await ada.ReadAsync(activity.Id)).Id, Is.EqualTo(activity.Id), "the activity stays");
        Assert.That(await _servers.MailsAboutAsync(activity.Id), Is.Empty);
        Assert.That(await moderator.CloseAsync(Guid.NewGuid(), resolution), Is.EqualTo("404 ReportNotFound"));
        Assert.That(await moderator.SendAsync("GET", $"/api/moderation/reports/{Guid.NewGuid()}"), Is.EqualTo("404 ReportNotFound"));
    }

    [Test]
    public async Task A_member_is_not_removed_with_a_report()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        await ada.SendAsync("PUT", "/api/members/me", new { bio = "Rude", notifyByEmail = false });
        var id = (await ben.ReportAsync(ReportKind.Member, ada.Id)).Id;
        Assert.That(await moderator.CloseAsync(id, ReportResolution.Removed), Is.EqualTo("400 InvalidInput"));
        Assert.That((await moderator.ReadReportAsync(id)).State, Is.EqualTo(ReportState.Open));
        Assert.That(await moderator.SendAsync("DELETE", $"/api/moderation/members/{ada.Id}/bio"), Is.EqualTo("204"));
        var page = await ada.GetAsync<OwnMemberDTO>("/api/members/me");
        Assert.That((page.Bio, page.NotifyByEmail), Is.EqualTo(("", false)), "nothing else of the page changes");
        Assert.That(await moderator.CloseAsync(id, ReportResolution.Handled), Is.EqualTo("204"));
        Assert.That(await moderator.SendAsync("DELETE", $"/api/moderation/members/{ben.Id}/bio"), Is.EqualTo("204"), "who has never written anything");
        Assert.That(await moderator.SendAsync("DELETE", $"/api/moderation/members/{Guid.NewGuid()}/bio"), Is.EqualTo("404 MemberNotFound"));
    }

    [Test]
    public async Task A_moderator_who_is_reported_does_not_learn_by_whom()
    {
        var (ben, moderator, other) = (await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync(), await _servers.SignUpModeratorAsync());
        var id = (await ben.ReportAsync(ReportKind.Activity, (await moderator.CreateAsync()).Id, "We met on Friday")).Id;
        var own = await moderator.ReadReportAsync(id);
        Assert.That((own.Reporter, own.Text), Is.EqualTo(((object?)null, "")));
        var full = await other.ReadReportAsync(id);
        Assert.That((full.Reporter!.Id, full.Text), Is.EqualTo((ben.Id, "We met on Friday")));
    }

    [TestCase(ReportResolution.Dismissed)]
    [TestCase(ReportResolution.Removed)]
    public async Task Nobody_but_an_administrator_judges_themselves(ReportResolution resolution)
    {
        var (ben, moderator, other) = (await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync(), await _servers.SignUpModeratorAsync());
        var target = await moderator.MakeAsync(ReportKind.Photo);
        var id = (await ben.ReportAsync(ReportKind.Photo, target)).Id;
        Assert.That(await moderator.CloseAsync(id, resolution), Is.EqualTo("403 CannotJudgeSelf"));
        Assert.That((await _servers.ReportsAboutAsync(target)).Single().State, Is.EqualTo(ReportState.Open));
        Assert.That(await moderator.PhotosAsync(), Has.Length.EqualTo(1));
        Assert.That(await other.CloseAsync(id, resolution), Is.EqualTo("204"));

        var admin = await _servers.SignUpAsync("Admin", Permission.SuperAdmin);
        id = (await ben.ReportAsync(ReportKind.Photo, await admin.MakeAsync(ReportKind.Photo), "We met on Friday")).Id;
        var own = await admin.ReadReportAsync(id);
        Assert.That((own.Reporter, own.Text), Is.EqualTo(((object?)null, "")), "nor does an administrator learn by whom");
        Assert.That(await admin.CloseAsync(id, resolution), Is.EqualTo("204"));
    }

    [Test]
    public async Task Moderators_see_no_address()
    {
        var moderator = await _servers.SignUpModeratorAsync();
        var accounts = new[] { "ada", "ben" }.Select(name => new AccountInfo
        {
            Id = Guid.CreateVersion7(),
            UserName = $"{name}{Guid.NewGuid():N}",
            DisplayName = name,
            ConfirmedEmail = $"{name}@example.com",
            Disabled = false
        }).ToArray();
        await using (var db = _servers.Open())
            foreach (var account in accounts)
                await TestAccounts.AddAsync(db, account);
        var id = (await _servers.BrowserOf(accounts[0].Id).ReportAsync(ReportKind.Member, accounts[1].Id)).Id;
        foreach (var path in new[] { "", $"/{id}" })
            Assert.That(await moderator.Client.GetStringAsync($"/api/moderation/reports{path}"), Does.Contain($"{id}").And.Not.Contain("example.com"));
    }

    private static (string? Title, string? Text, Guid? ActivityId, Guid? PhotoId) partsOf(ReportTargetDTO? target) =>
        (target!.Title, target.Text, target.ActivityId, target.PhotoId);
}
