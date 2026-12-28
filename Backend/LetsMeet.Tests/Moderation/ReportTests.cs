using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Comments;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Photos;

namespace LetsMeet.Tests.Moderation;

/// <summary>What members report.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportTests(InternalDbType type)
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
    public async Task Everybody_reports_a_thing_once()
    {
        var (ada, ben, cem) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        foreach (var kind in ModerationCalls.AllKinds)
        {
            var target = await ada.MakeAsync(kind);
            var (status, id) = await ben.ReportAsync(kind, target, "  Please look at this.\n");
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created), $"{kind}");
            Assert.That(await _servers.BrowserOf(ben.Id).ReportAsync(kind, target, "Again!"), Is.EqualTo((HttpStatusCode.OK, id)));
            var stored = (await _servers.ReportsAboutAsync(target)).Single();
            Assert.That((stored.Id, stored.ReporterId, stored.ReportedMemberId, stored.Kind), Is.EqualTo((id, (Guid?)ben.Id, (Guid?)ada.Id, kind)));
            Assert.That((stored.Reason, stored.Text, stored.State), Is.EqualTo((ReportReason.Harassment, "Please look at this.", ReportState.Open)));
            Assert.That((await cem.ReportAsync(kind, target)).Status, Is.EqualTo(HttpStatusCode.Created), "somebody else");
        }
    }

    [Test]
    public async Task Nobody_reports_what_is_their_own()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        foreach (var kind in ModerationCalls.AllKinds)
            Assert.That(await ada.TryReportAsync(kind, await ada.MakeAsync(kind)), Is.EqualTo("400 CannotReportOwn"), $"{kind}");
        var comment = (await ben.StoreAsync((await ada.CreateAsync()).Id, "Not mine")).Comment.Id;
        Assert.That(await ada.TryReportAsync(ReportKind.Comment, comment), Is.EqualTo("201"), "a comment of somebody else on one's own activity");
    }

    [Test]
    public async Task What_members_do_not_see_cannot_be_reported()
    {
        var (ada, ben, cem) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var removed = await ada.StoreAsync((await cem.CreateAsync()).Id, "Gone");
        await ada.RemoveAsync(removed.Comment.ActivityId, removed.Comment.Id);
        Assert.That(await ben.TryReportAsync(ReportKind.Comment, removed.Comment.Id), Is.EqualTo("404 ReportTargetNotFound"));
        Assert.That(await ben.TryReportAsync(ReportKind.Photo, ada.Id), Is.EqualTo("404 ReportTargetNotFound"), "the id of something else");
        var targets = new List<(ReportKind Kind, Guid Id)>();
        foreach (var kind in ModerationCalls.AllKinds)
            targets.Add((kind, await ada.MakeAsync(kind)));
        // The comment of somebody who is visible, on an activity of somebody who is not.
        targets.Add((ReportKind.Comment, (await cem.StoreAsync((await ada.CreateAsync()).Id, "Hidden with the activity")).Comment.Id));
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, ada.Id);
        foreach (var (kind, id) in targets)
        {
            Assert.That(await ben.TryReportAsync(kind, id), Is.EqualTo("404 ReportTargetNotFound"), $"{kind} of a disabled account");
            Assert.That(await ben.TryReportAsync(kind, Guid.NewGuid()), Is.EqualTo("404 ReportTargetNotFound"), $"{kind} that never was");
        }
    }

    [Test]
    public async Task The_21st_report_of_a_day_is_one_too_many()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var activities = new List<Guid>();
        for (var i = 0; i < 21; i++)
            activities.Add(await _servers.AddActivityAsync(ada.Id));
        var before = _servers.Clock.Now;
        foreach (var id in activities.Take(20))
        {
            Assert.That(await ben.TryReportAsync(ReportKind.Activity, id), Is.EqualTo("201"));
            _servers.Clock.Now += TimeSpan.FromMinutes(1);
        }
        using (var response = await _servers.BrowserOf(ben.Id).Client.PostAsJsonAsync("/api/reports", new { kind = "Activity", targetId = activities[20], reason = "Spam" }))
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(response.Headers.RetryAfter!.Delta, Is.EqualTo(TimeSpan.FromHours(24) - TimeSpan.FromMinutes(20)));
        }
        Assert.That(await ben.TryReportAsync(ReportKind.Activity, activities[3]), Is.EqualTo("200"), "one that was sent before is not another one");
        _servers.Clock.Now = before.AddDays(1);
        Assert.That(await ben.TryReportAsync(ReportKind.Activity, activities[20]), Is.EqualTo("201"));
    }

    [Test]
    public async Task The_reporter_learns_only_that_it_arrived()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpModeratorAsync());
        var target = await ada.MakeAsync(ReportKind.Photo);
        var (_, id) = await ben.ReportAsync(ReportKind.Photo, target);
        Assert.That(await moderator.CloseAsync(id, ReportResolution.Removed), Is.EqualTo("204"));
        using var response = await ben.Client.PostAsJsonAsync("/api/reports", new { kind = "Photo", targetId = target, reason = "Other" });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the same answer as before, although the photo is gone");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.EnumerateObject().Select(p => (p.Name, p.Value.GetGuid())), Is.EqualTo(new[] { ("id", id) }));
    }

    [Test]
    public async Task An_account_that_is_gone_leaves_no_report()
    {
        var ben = await _servers.SignUpAsync();
        var target = await _servers.AddActivityAsync();
        await using (var db = _servers.Open())
            await TestAccounts.DeleteAsync(db, ben.Id);
        Assert.That(await ben.TryReportAsync(ReportKind.Activity, target), Is.EqualTo("401 LoginRequired"));
        Assert.That(await _servers.ReportsAboutAsync(target), Is.Empty);
    }

    [TestCase("a\u0000b")]
    [TestCase("a\u0007b")]
    public async Task Text_with_characters_that_nobody_sees_is_refused(string text)
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        Assert.That(await ben.TryReportAsync(ReportKind.Member, ada.Id, text), Is.EqualTo("400 InvalidInput"));
        Assert.That(await ben.TryReportAsync(ReportKind.Member, ada.Id, new string('x', 501)), Is.EqualTo("400 InvalidInput"));
        Assert.That(await ben.TryReportAsync(ReportKind.Member, ada.Id, "Two lines\n<b>and</b> more 👀"), Is.EqualTo("201"));
        Assert.That((await _servers.ReportsAboutAsync(ada.Id)).Single().Text, Is.EqualTo("Two lines\n<b>and</b> more 👀"));
    }
}
