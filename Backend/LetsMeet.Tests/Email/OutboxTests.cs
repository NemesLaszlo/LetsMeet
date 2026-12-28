using System.Collections.Concurrent;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Email.Settings;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Tests.Email;

/// <summary>The mails that wait, with a mail server that takes, refuses or is away. The tests say when a server sends.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Self)]
public sealed class OutboxTests(InternalDbType type) : IAsyncDisposable
{
    private readonly ConcurrentQueue<string> _log = new();
    private readonly SmtpStandIn _smtp = new();
    private TwoServers _servers = null!;

    [SetUp]
    public async Task Start() => _servers = await TwoServers.StartAsync(type,
        addServices: services => services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(_log)), settings: MailCalls.SettingsFor(_smtp));

    public async ValueTask DisposeAsync()
    {
        if (_servers != null)
            await _servers.DisposeAsync();
        _smtp.Dispose();
    }

    [Test]
    public async Task Two_servers_send_each_mail_once()
    {
        var ada = await _servers.AddAccountAsync("ada");
        // More than a server reads at once.
        await _servers.AddMailsAsync([.. Enumerable.Range(0, 70).Select(i => MailCalls.Row(ada.Id, $"Activity {i}"))]);
        await Task.WhenAll(_servers.SendMailsAsync(0), _servers.SendMailsAsync(1));
        Assert.That(subjectsSent(), Is.EquivalentTo(Enumerable.Range(0, 70).Select(i => $"Canceled: Activity {i}")));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [Test]
    public async Task What_a_host_does_reaches_those_who_go()
    {
        var host = await _servers.SignUpAsync();
        var guest = _servers.BrowserOf((await _servers.AddAccountAsync("ben")).Id);
        var id = (await host.CreateAsync(ActivityCalls.Form("Tea & <b>cake</b>"))).Id;
        await guest.JoinAsync(id);
        // Whoever sends a request can write any address into it.
        host.Client.DefaultRequestHeaders.Host = "evil.example.net";
        Assert.That(await host.CancelAsync(id), Is.EqualTo("200"));
        await _servers.SendMailsAsync(0);
        Assert.That(await host.ReactivateAsync(id), Is.EqualTo("200"));
        await _servers.SendMailsAsync(1);
        Assert.That(await host.EditAsync(id, ActivityCalls.Form("Tea & <b>cake</b>", venue: "The park")), Is.EqualTo("200"));
        await _servers.SendMailsAsync(0);
        Assert.That(await host.DeleteAsync(id), Is.EqualTo("204"));
        await _servers.SendMailsAsync(1);

        var mails = _smtp.ReadMails();
        Assert.That(mails.Select(m => m.Subject), Is.EqualTo(new[]
        {
            "Canceled: Tea & <b>cake</b>", "Takes place after all: Tea & <b>cake</b>", "New time or place: Tea & <b>cake</b>", "Removed: Tea & <b>cake</b>"
        }));
        Assert.That(mails.Select(m => m.To.ToString()), Is.All.EqualTo("ben@example.com"));
        Assert.That(mails.Select(m => m.HtmlBody), Is.All.Contains("Tea &amp; &lt;b&gt;cake&lt;/b&gt;").And.All.Contains(TwoServers.PublicUrl));
        Assert.That(mails.Select(m => m.TextBody), Is.All.Contains(TwoServers.PublicUrl));
        Assert.That(_smtp.Mails, Has.None.Contains("evil"));
    }

    [Test]
    public async Task Only_who_wants_mails_and_has_a_confirmed_address_gets_them()
    {
        var (ada, switchedOn, switchedOff) = (await _servers.AddAccountAsync("ada"), await _servers.AddAccountAsync("on"), await _servers.AddAccountAsync("off"));
        var (unconfirmed, disabled, gone) =
            (await _servers.AddAccountAsync("unconfirmed", isConfirmed: false), await _servers.AddAccountAsync("disabled"), await _servers.AddAccountAsync("gone"));
        await using (var db = _servers.Open())
        {
            db.Members.AddRange(new Member { Id = switchedOn.Id }, new Member { Id = switchedOff.Id, NotifyByEmail = false });
            await db.SaveChangesAsync();
            await TestAccounts.DisableAsync(db, disabled.Id);
            await TestAccounts.DeleteAsync(db, gone.Id);
        }
        await _servers.AddMailsAsync([.. new[] { ada, switchedOn, switchedOff, unconfirmed, disabled, gone }.Select(a => MailCalls.Row(a.Id))]);
        await _servers.SendMailsAsync(0);
        Assert.That(_smtp.ReadMails().Select(m => m.To.ToString()), Is.EquivalentTo(new[] { "ada@example.com", "on@example.com" }));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty, "the others are not tried again");
    }

    [Test]
    public async Task After_five_refused_tries_a_mail_is_dropped()
    {
        var ada = await _servers.AddAccountAsync("ada");
        var row = MailCalls.Row(ada.Id);
        await _servers.AddMailsAsync(row);
        _smtp.RefuseRecipients = true;
        for (var refused = 1; refused <= OutboxLimits.MaxAttempts; refused++)
        {
            await _servers.SendMailsAsync(0);
            await _servers.SendMailsAsync(1);
            Assert.That(tries(), Is.EqualTo(refused));
            if (refused == OutboxLimits.MaxAttempts)
                break;
            _servers.Clock.Now += OutboxLimits.RetryWaits[refused - 1] - TimeSpan.FromSeconds(1);
            await _servers.SendMailsAsync(1);
            Assert.That(tries(), Is.EqualTo(refused), "it waits");
            _servers.Clock.Now += TimeSpan.FromSeconds(1);
        }
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
        Assert.That(_log.Where(line => line.Contains("is dropped after 5 tries")), Has.One.Contains($"{ada.Id}").And.One.Contains($"{row.ActivityId}"));
        Assert.That(_log, Has.Some.Contains("<(the address)> is unknown").And.None.Contains("ada@example.com"));

        int tries() => _smtp.Commands.Count(command => command.StartsWith("RCPT", StringComparison.Ordinal));
    }

    [Test]
    public async Task A_mail_that_is_refused_stops_no_other_one()
    {
        var (broken, ada) = (await _servers.AddAccountAsync("not an address, "), await _servers.AddAccountAsync("ada"));
        await _servers.AddMailsAsync(MailCalls.Row(broken.Id), MailCalls.Row(ada.Id));
        await _servers.SendMailsAsync(0);
        Assert.That(_smtp.ReadMails().Select(m => m.To.ToString()), Is.EqualTo(new[] { "ada@example.com" }));
        Assert.That((await _servers.WaitingMailsAsync()).Select(m => (m.ToAccountId, m.Attempts)), Is.EqualTo(new[] { (broken.Id, 1) }));
    }

    [Test]
    public async Task A_mail_server_that_is_away_for_a_day_loses_no_mail_and_does_not_fill_the_log()
    {
        var ada = await _servers.AddAccountAsync("ada");
        await _servers.AddMailsAsync([
            .. Enumerable.Range(0, 10).Select(i => MailCalls.Row(ada.Id, $"Activity {i}")),
            MailCalls.Row(ada.Id, "Over by then", startsAt: TwoServers.Start.UtcDateTime.AddHours(5))
        ]);
        _smtp.IsAway = true;
        for (var minute = 0; minute < 24 * 60; minute++)
        {
            await _servers.SendMailsAsync(minute % 2);
            _servers.Clock.Now += TimeSpan.FromMinutes(1);
        }
        Assert.That((await _servers.WaitingMailsAsync()).Select(m => m.Attempts), Is.EqualTo(Enumerable.Repeat(0, 10)), "nothing against the mails");
        // Each of the two servers tries it every 5 to 6 minutes.
        Assert.That(_smtp.Connections, Is.InRange(24 * 60 / 6 * 2 - 2, 24 * 60 / 5 * 2));
        Assert.That(_log.Count(line => line.StartsWith("The mail server does not take mails", StringComparison.Ordinal)), Is.InRange(2, 2 * 24));
        Assert.That(_log.Count(line => line.StartsWith("The mail server refused", StringComparison.Ordinal)), Is.Zero);
        Assert.That(_log, Has.One.EndsWith("their activities began before the mail server took them: 1"));

        _smtp.IsAway = false;
        _servers.Clock.Now += OutboxLimits.OutageWait;
        await Task.WhenAll(_servers.SendMailsAsync(0), _servers.SendMailsAsync(1));
        Assert.That(subjectsSent(), Is.EquivalentTo(Enumerable.Range(0, 10).Select(i => $"Canceled: Activity {i}")));
        Assert.That(_log, Has.Some.EqualTo("The mail server takes mails again"));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [Test]
    public async Task Nothing_is_sent_about_an_activity_that_has_begun()
    {
        var ada = await _servers.AddAccountAsync("ada");
        var now = TwoServers.Start.UtcDateTime;
        await _servers.AddMailsAsync([
            .. Enumerable.Range(0, 60).Select(i => MailCalls.Row(ada.Id, "It has begun", startsAt: now.AddMinutes(-i))),
            MailCalls.Row(ada.Id, "It begins soon", startsAt: now.AddMinutes(1))
        ]);
        await _servers.SendMailsAsync(0);
        Assert.That(subjectsSent(), Is.EqualTo(new[] { "Canceled: It begins soon" }));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    private string[] subjectsSent() => [.. _smtp.ReadMails().Select(m => m.Subject!)];
}
