using LetsMeet.Common.Services.Accounts;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Email.Services.Outbox;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Email;

/// <summary>What the tests of the mails do again and again.</summary>
internal static class MailCalls
{
    /// <summary>What a server needs to send its mails to this one.</summary>
    public static (string, string)[] SettingsFor(SmtpStandIn smtp) => [("EmailSettings:SmtpPort", $"{smtp.Port}")];

    /// <summary>An account that gets mails, unless the test says otherwise.</summary>
    public static async Task<AccountInfo> AddAccountAsync(this TwoServers servers, string name, bool isConfirmed = true)
    {
        var account = new AccountInfo
        {
            Id = Guid.CreateVersion7(),
            UserName = name,
            DisplayName = name,
            ConfirmedEmail = isConfirmed ? $"{name}@example.com" : null,
            Disabled = false
        };
        await using var db = servers.Open();
        await TestAccounts.AddAsync(db, account);
        return account;
    }

    /// <summary>A mail that is due, about an activity a day later. The title tells the mails of a test apart.</summary>
    public static OutgoingMail Row(Guid to, string title = "Coffee by the river", OutgoingMailKind kind = OutgoingMailKind.Canceled, DateTime? startsAt = null) => new()
    {
        ToAccountId = to,
        ActivityId = Guid.CreateVersion7(),
        Kind = kind,
        Title = title,
        StartsAt = startsAt ?? TwoServers.Start.UtcDateTime.AddDays(3),
        TimeZone = "Europe/Budapest",
        NextAttemptAt = TwoServers.Start.UtcDateTime,
        CreatedAt = TwoServers.Start.UtcDateTime
    };

    public static async Task AddMailsAsync(this TwoServers servers, params OutgoingMail[] mails)
    {
        await using var db = servers.Open();
        db.OutgoingMails.AddRange(mails);
        await db.SaveChangesAsync();
    }

    public static async Task<OutgoingMail[]> WaitingMailsAsync(this TwoServers servers)
    {
        await using var db = servers.Open();
        return await db.OutgoingMails.AsNoTracking().ToArrayAsync();
    }

    /// <summary>One run of the job on a server.</summary>
    public static async Task SendMailsAsync(this TwoServers servers, int server, CancellationToken cancelToken = default)
    {
        await using var scope = servers.ServicesOf(server).CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IOutboxSender>().SendDueAsync(cancelToken);
    }
}
