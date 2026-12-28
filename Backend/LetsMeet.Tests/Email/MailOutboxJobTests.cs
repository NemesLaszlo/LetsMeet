using LetsMeet.Common.Settings;
using LetsMeet.Services.Email.Settings;
using LetsMeet.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Email;

[Parallelizable(ParallelScope.All)]
public sealed class MailOutboxJobTests
{
    [Test]
    public async Task The_job_sends_by_itself()
    {
        using var smtp = new SmtpStandIn();
        await using var servers = await TwoServers.StartAsync(InternalDbType.Sqlite,
            addServices: services => services.Configure<MailOutboxSettings>(job => job.Enabled = true), settings: MailCalls.SettingsFor(smtp));
        await servers.AddMailsAsync(MailCalls.Row((await servers.AddAccountAsync("ada")).Id));
        _ = servers.ServicesOf(0);
        Assert.That(() => smtp.Mails, Has.Count.EqualTo(1).After(40_000, 100));
    }

    [Test]
    public void It_runs_every_15_seconds_without_a_setting()
    {
        var settings = new MailOutboxSettings();
        Assert.That((settings.Enabled, settings.IntervalSettings.Interval), Is.EqualTo((true, TimeSpan.FromSeconds(15))));
    }

    [Test]
    public async Task Without_a_mail_server_only_what_is_over_goes()
    {
        await using var servers = await TwoServers.StartAsync(InternalDbType.Sqlite, withMail: false);
        var ada = await servers.AddAccountAsync("ada");
        await servers.AddMailsAsync(MailCalls.Row(ada.Id, "Coffee"), MailCalls.Row(ada.Id, "Tea", startsAt: TwoServers.Start.UtcDateTime));
        await servers.SendMailsAsync(0);
        Assert.That((await servers.WaitingMailsAsync()).Select(m => m.Title), Is.EqualTo(new[] { "Coffee" }));
    }
}
