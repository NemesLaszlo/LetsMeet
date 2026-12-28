using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Comments;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Photos;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Moderation;

/// <summary>What happens when moderators, owners and reporters act at the same moment, on two servers.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class ModerationRaceTests(InternalDbType type)
{
    // One time can go well by chance.
    private const int Times = 8;

    private readonly TempFolder _files = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await PhotoCalls.StartAsync(type, _files, null, ("ActivitySettings:MaxPerDay", "100"));

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
        _files.Dispose();
    }

    [TestCase(ReportResolution.Removed)]
    [TestCase(ReportResolution.Dismissed)]
    public async Task Of_two_moderators_who_settle_the_same_report_one_does_it(ReportResolution resolution)
    {
        var (ada, ben, moderators) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await twoModeratorsAsync());
        for (var time = 0; time < Times; time++)
        {
            var activity = await ada.CreateAsync();
            await ben.JoinAsync(activity.Id);
            var report = (await ben.ReportAsync(ReportKind.Activity, activity.Id)).Id;
            var answers = await Task.WhenAll(moderators.Concat(moderators).Select(m => m.CloseAsync(report, resolution)));
            Assert.That(answers, Is.EquivalentTo(new[] { "204", "409 ReportAlreadyClosed", "409 ReportAlreadyClosed", "409 ReportAlreadyClosed" }));
            Guid[] mailed = resolution == ReportResolution.Removed ? [ada.Id, ben.Id] : [];
            Assert.That(await _servers.MailsAboutAsync(activity.Id), Is.EquivalentTo(mailed.Select(id => (id, OutgoingMailKind.Removed))), "one round");
            Assert.That((await _servers.ReportsAboutAsync(activity.Id)).Single().ClosedById, Is.EqualTo(moderators[Array.IndexOf(answers, "204") % 2].Id));
        }
    }

    [Test]
    public async Task Of_two_decisions_about_one_thing_nothing_of_the_second_stays()
    {
        var (ada, ben, cem, moderators) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync(), await twoModeratorsAsync());
        for (var time = 0; time < Times; time++)
        {
            var activity = await ada.CreateAsync();
            await ben.JoinAsync(activity.Id);
            // Two reports about the same activity: each moderator has another one open.
            var (one, other) = ((await ben.ReportAsync(ReportKind.Activity, activity.Id)).Id, (await cem.ReportAsync(ReportKind.Activity, activity.Id)).Id);
            // Both orders, because the first one that is sent often wins.
            var remove = time % 2 == 0 ? removeAsync() : null;
            var dismiss = moderators[0].CloseAsync(one, ReportResolution.Dismissed);
            remove ??= removeAsync();
            Assert.That(await Task.WhenAll(dismiss, remove), Is.EquivalentTo(new[] { "204", "409 ReportAlreadyClosed" }));
            var isRemoved = await remove == "204";
            var reports = await _servers.ReportsAboutAsync(activity.Id);
            Assert.That(reports.Select(r => (r.State, r.Resolution)),
                Is.EqualTo(Enumerable.Repeat((ReportState.Closed, isRemoved ? ReportResolution.Removed : ReportResolution.Dismissed), 2)));
            Assert.That(await ada.SendAsync("GET", $"/api/activities/{activity.Id}"), Is.EqualTo(isRemoved ? "404 ActivityNotFound" : "200"));
            Assert.That(await _servers.MailsAboutAsync(activity.Id), Has.Length.EqualTo(isRemoved ? 2 : 0));

            Task<string> removeAsync() => moderators[1].CloseAsync(other, ReportResolution.Removed);
        }
    }

    [Test]
    public async Task Decisions_about_different_things_do_not_disturb_each_other()
    {
        var (ada, moderators) = (await _servers.SignUpAsync(), await twoModeratorsAsync());
        for (var time = 0; time < Times; time++)
        {
            var ben = await _servers.SignUpAsync(); // a new one each time, because of the limit of a day
            var reports = new List<Guid>();
            for (var i = 0; i < 10; i++)
                reports.Add((await ben.ReportAsync(ReportKind.Activity, await _servers.AddActivityAsync(ada.Id))).Id);
            var answers = await Task.WhenAll(reports.Select((report, i) =>
                moderators[i % 2].CloseAsync(report, i % 3 == 0 ? ReportResolution.Removed : ReportResolution.Dismissed)));
            Assert.That(answers, Is.All.EqualTo("204"));
        }
    }

    [Test]
    public async Task A_thing_that_its_owner_deletes_meanwhile_is_removed_once()
    {
        var (ada, ben, moderator) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), (await twoModeratorsAsync())[1]);
        for (var time = 0; time < Times; time++)
        {
            var (activity, own, photo) = (await ada.CreateAsync(), await ben.CreateAsync(), await ada.AddPhotoAsync());
            await ben.JoinAsync(activity.Id);
            var comment = (await ada.StoreAsync(own.Id, "Rude")).Comment;
            var reporter = await _servers.SignUpAsync(); // a new one each time, because of the limit of a day
            var reports = new[]
            {
                (await reporter.ReportAsync(ReportKind.Activity, activity.Id)).Id, (await reporter.ReportAsync(ReportKind.Comment, comment.Id)).Id,
                (await reporter.ReportAsync(ReportKind.Photo, photo.Id)).Id
            };
            var closes = reports.Select(r => moderator.CloseAsync(r, ReportResolution.Removed)).ToArray();
            var deletes = new[] { ada.DeleteAsync(activity.Id), ada.RemoveAsync(own.Id, comment.Id), ada.DeletePhotoAsync(photo.Id) };
            Assert.That(await Task.WhenAll(closes), Is.All.EqualTo("204"));
            Assert.That(await Task.WhenAll(deletes), Is.All.EqualTo("204").Or.EqualTo("404 ActivityNotFound").Or.EqualTo("404 PhotoNotFound"));
            // The host gets a mail when the moderator was faster, and Ben gets one either way.
            var mails = await _servers.MailsAboutAsync(activity.Id);
            Assert.That(mails.Count(m => m.To == ben.Id), Is.EqualTo(1));
            Assert.That(mails, Has.Length.EqualTo(await deletes[0] == "204" ? 1 : 2));
            Assert.That((await ben.ChangesAsync(own.Id, 0)).LastSequence, Is.EqualTo(2), "one number for the comment, one for its removal");
            Assert.That(_files.FilesOf(ada.Id), Is.Empty);
        }
        await using var db = _servers.Open();
        Assert.That(await db.FileCleanups.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task A_report_that_arrives_while_the_thing_is_removed_can_be_settled()
    {
        var (ada, ben, moderators) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await twoModeratorsAsync());
        var reporters = await _servers.SignUpAsync(4);
        for (var time = 0; time < Times; time++)
        {
            var activity = (await ada.CreateAsync()).Id;
            var first = (await ben.ReportAsync(ReportKind.Activity, activity)).Id;
            var reports = reporters.Take(2).Select(r => r.TryReportAsync(ReportKind.Activity, activity)).ToArray();
            var close = moderators[0].CloseAsync(first, ReportResolution.Removed);
            reports = [.. reports, .. reporters.Skip(2).Select(r => r.TryReportAsync(ReportKind.Activity, activity))];
            Assert.That(await close, Is.EqualTo("204"));
            var answers = await Task.WhenAll(reports);
            Assert.That(answers, Is.All.EqualTo("201").Or.EqualTo("404 ReportTargetNotFound"));
            var stored = await _servers.ReportsAboutAsync(activity);
            Assert.That(stored, Has.Length.EqualTo(1 + answers.Count(a => a == "201")));
            // One that was stored too late to be closed with the others says that the activity is gone.
            if (stored.FirstOrDefault(r => r.State == ReportState.Open) is { } late)
            {
                Assert.That((await moderators[1].ReadReportAsync(late.Id)).Target, Is.Null);
                Assert.That(await moderators[1].CloseAsync(late.Id, ReportResolution.Dismissed), Is.EqualTo("204"));
            }
            Assert.That((await _servers.ReportsAboutAsync(activity)).Select(r => r.State), Is.All.EqualTo(ReportState.Closed));
        }
    }

    [Test]
    public async Task A_report_that_is_sent_twice_at_once_is_one()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var browsers = new[] { _servers.BrowserAt(0, ben.Id), _servers.BrowserAt(1, ben.Id) };
        for (var time = 0; time < Times; time++)
        {
            var target = await _servers.AddActivityAsync(ada.Id);
            var answers = await Task.WhenAll(browsers.Concat(browsers).Select(b => b.ReportAsync(ReportKind.Activity, target)));
            Assert.That(answers.Select(a => a.Id).Distinct().Count(), Is.EqualTo(1));
            Assert.That(answers.Count(a => a.Status == System.Net.HttpStatusCode.Created), Is.EqualTo(1));
            Assert.That(await _servers.ReportsAboutAsync(target), Has.Length.EqualTo(1));
        }
    }

    [Test]
    public async Task A_report_about_an_account_that_is_deleted_meanwhile_is_stored_or_refused()
    {
        var ben = await _servers.SignUpAsync();
        for (var time = 0; time < Times; time++)
        {
            var ada = await _servers.SignUpAsync();
            var (report, delete) = (ben.TryReportAsync(ReportKind.Member, ada.Id), deleteAsync(ada.Id));
            Assert.That(await report, Is.EqualTo("201").Or.EqualTo("404 ReportTargetNotFound"));
            await delete;
        }

        async Task deleteAsync(Guid id)
        {
            await using var db = _servers.Open();
            try
            {
                await TestAccounts.DeleteAsync(db, id);
            }
            catch (System.Data.Common.DbException)
            {
                // The report was faster. The database then keeps the account, and whoever deletes it has to take care of the report first.
            }
        }
    }

    private async Task<Browser[]> twoModeratorsAsync() =>
        [_servers.BrowserAt(0, (await _servers.SignUpAsync()).Id, Permission.Moderator), _servers.BrowserAt(1, (await _servers.SignUpAsync()).Id, Permission.Moderator)];
}
