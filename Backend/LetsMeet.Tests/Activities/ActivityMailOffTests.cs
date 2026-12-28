using LetsMeet.Common.Settings;
using LetsMeet.Tests.Infrastructure;

namespace LetsMeet.Tests.Activities;

[Parallelizable(ParallelScope.All)]
public sealed class ActivityMailOffTests
{
    [Test]
    public async Task Without_a_mail_server_nothing_waits_for_one()
    {
        await using var host = await TwoServers.StartAsync(InternalDbType.Sqlite, withMail: false);
        var (ada, ben) = (await host.SignUpAsync(), await host.SignUpAsync());
        var id = (await ada.CreateAsync()).Id;
        await ben.JoinAsync(id);
        Assert.That(new[] { await ada.CancelAsync(id), await ada.ReactivateAsync(id) }, Is.All.EqualTo("200"));
        Assert.That(await host.MailsAboutAsync(id), Is.Empty);
        await using var db = host.Open();
        Assert.That(db.Activities.Single(a => a.Id == id).MailRounds, Is.Zero, "a mail server that comes later finds all rounds left");
    }
}
