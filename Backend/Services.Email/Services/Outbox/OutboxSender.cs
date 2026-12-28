using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Email.Services.Texts;
using LetsMeet.Services.Email.Settings;
using MailKit.Net.Smtp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace LetsMeet.Services.Email.Services.Outbox;

internal sealed class OutboxSender(IEmailDbContext db, IEmailSender sender, IMailAddressQuery addresses, ActivityMailText text, MailServerState server,
    TimeProvider time, ILogger<OutboxSender> log) : IOutboxSender
{
    private const int BatchSize = 50;

    private DateTime now => time.GetUtcNow().UtcDateTime;

    public async Task SendDueAsync(CancellationToken cancelToken)
    {
        // This also happens without a mail server, because somebody can have removed it from the settings since.
        await dropLateOnesAsync(cancelToken);

        if (!sender.IsEnabled)
            return;

        var ids = await findNextAsync(cancelToken);
        while (ids.Length > 0 && !server.IsAway)
        {
            foreach (var id in ids)
                if (!server.IsAway)
                    await sendAsync(id, cancelToken);

            ids = await findNextAsync(cancelToken);
        }
    }

    private async Task sendAsync(Guid id, CancellationToken cancelToken)
    {
        // 1. Take the mail, so that no other server sends it too.
        var mail = await takeAsync(id, cancelToken);
        if (mail == null)
            return;

        // 2. Ask for the address now and not when the mail was written: people switch mails off, and accounts are disabled.
        var address = await addresses.FindAsync(mail.ToAccountId, cancelToken);
        if (address == null)
        {
            await deleteAsync(mail.Id, cancelToken);
            return;
        }

        // Every server that tried it before has ended while it did. The mail itself could be the reason.
        if (mail.Attempts > OutboxLimits.MaxAttempts)
        {
            await dropAsync(mail, "the server that sent it ended each time", cancelToken);
            return;
        }

        // 3. Send it.
        try
        {
            await handOverAsync(mail, address, cancelToken);
        }
        // When the application stops, nobody knows how far the mail came. The claim ends by itself, and then it is tried again.
        catch (Exception ex) when (!cancelToken.IsCancellationRequested)
        {
            await noteFailureAsync(mail, address, ex, cancelToken);
            return;
        }
        server.NoteSuccess();

        // 4. Delete it by its id, because a newer change can have put other mails in its place meanwhile, and those have to go out too.
        // The token is left out: the mail is on its way, and an application that stops now would send it again after its next start.
        await deleteAsync(mail.Id, CancellationToken.None);
    }

    private Task<Guid[]> findNextAsync(CancellationToken cancelToken) =>
        sendable(now).OrderBy(m => m.NextAttemptAt).ThenBy(m => m.Id).Select(m => m.Id).Take(BatchSize).ToArrayAsync(cancelToken);

    /// <returns>The mail, or null when another server was faster or a newer change has replaced it.</returns>
    private async Task<OutgoingMail?> takeAsync(Guid id, CancellationToken cancelToken)
    {
        // The database looks at the condition and changes the row in one step, so two servers cannot both change it. The try counts from
        // here on, so a mail that ends the program each time is dropped some day too.
        var until = now + OutboxLimits.ClaimTime;
        var changed = await sendable(now).Where(m => m.Id == id).ExecuteUpdateAsync(m => m
            .SetProperty(x => x.NextAttemptAt, until)
            .SetProperty(x => x.Attempts, x => x.Attempts + 1), cancelToken);
        if (changed == 0)
            return null;

        return await db.OutgoingMails.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancelToken);
    }

    private async Task handOverAsync(OutgoingMail mail, string address, CancellationToken cancelToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
        limit.CancelAfter(OutboxLimits.LongestTry);

        await sender.SendAsync(text.Write(mail, address), limit.Token);
    }

    private async Task noteFailureAsync(OutgoingMail mail, string address, Exception ex, CancellationToken cancelToken)
    {
        log.LogDebug(ex, "A mail could not be sent");
        var reason = describe(ex, address);

        if (isAboutThisMail(ex))
        {
            server.NoteSuccess();
            await noteRefusalAsync(mail, reason, cancelToken);
            return;
        }

        // It goes behind all others that are due: a mail at which the mail server itself fails does not keep them waiting. The try does not count.
        server.NoteFailure(reason);
        await releaseAsync(mail, now + OutboxLimits.OutageWait, mail.Attempts - 1, cancelToken);
    }

    private async Task noteRefusalAsync(OutgoingMail mail, string reason, CancellationToken cancelToken)
    {
        if (mail.Attempts >= OutboxLimits.MaxAttempts)
        {
            await dropAsync(mail, reason, cancelToken);
            return;
        }

        var next = now + OutboxLimits.RetryWaits[mail.Attempts - 1];
        await releaseAsync(mail, next, mail.Attempts, cancelToken);
        log.LogWarning("The mail server refused a mail to the account {AccountId}. The next try is at {Next:u}. If this happens to every mail, check "
            + "EmailSettings and the mail server. The reason: {Reason}", mail.ToAccountId, next, reason);
    }

    /// <summary>
    /// Whether the mail server has said no to this mail. Everything else, such as a refused login or sender, concerns all mails alike and
    /// says nothing against this one.
    /// </summary>
    private static bool isAboutThisMail(Exception ex)
    {
        // The address is none, so no mail could be made for it.
        if (ex is ParseException or ArgumentException)
            return true;

        if (ex is not SmtpCommandException answer)
            return false;

        // With this code a mail server says goodbye, whatever it was asked.
        if (answer.StatusCode == SmtpStatusCode.ServiceNotAvailable)
            return false;

        return answer.ErrorCode is SmtpErrorCode.RecipientNotAccepted or SmtpErrorCode.MessageNotAccepted;
    }

    /// <summary>Why it failed, in one line. Mail servers like to repeat the address in their answer, and it does not belong in the log.</summary>
    private static string describe(Exception ex, string address)
    {
        if (ex is OperationCanceledException)
            return $"it took longer than {OutboxLimits.LongestTry.TotalMinutes:0} minutes";

        return OneLine.Of(ex.Message.Replace(address, "(the address)", StringComparison.OrdinalIgnoreCase)).TrimEnd('.');
    }

    /// <summary>
    /// Gives a mail back. It changes nothing when the claim of this server has ended, because another one may be sending the mail right now.
    /// </summary>
    private Task<int> releaseAsync(OutgoingMail mail, DateTime next, int attempts, CancellationToken cancelToken) =>
        db.OutgoingMails.Where(m => m.Id == mail.Id && m.NextAttemptAt == mail.NextAttemptAt)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.NextAttemptAt, next).SetProperty(x => x.Attempts, attempts), cancelToken);

    private async Task dropAsync(OutgoingMail mail, string reason, CancellationToken cancelToken)
    {
        await deleteAsync(mail.Id, cancelToken);
        log.LogWarning("A mail to the account {AccountId} is dropped after {Tries} tries, so this person is not told that the activity {ActivityId} "
            + "changed. The reason: {Reason}", mail.ToAccountId, OutboxLimits.MaxAttempts, mail.ActivityId, reason);
    }

    private Task<int> deleteAsync(Guid id, CancellationToken cancelToken) =>
        db.OutgoingMails.Where(m => m.Id == id).ExecuteDeleteAsync(cancelToken);

    /// <summary>Drops the mails about activities that have begun. They help nobody any more.</summary>
    private async Task dropLateOnesAsync(CancellationToken cancelToken)
    {
        var dropped = 0;

        // The ids are read first, and the rows are deleted by them. A statement that searches for the rows it deletes also waits for those that
        // a request holds, and SQL Server ends one of two that wait for each other.
        var ids = await findLateOnesAsync(cancelToken);
        while (ids.Length > 0)
        {
            var part = ids;
            dropped += await db.OutgoingMails.Where(m => part.Contains(m.Id)).ExecuteDeleteAsync(cancelToken);
            ids = await findLateOnesAsync(cancelToken);
        }

        if (dropped > 0)
            log.LogWarning("Mails that are dropped, because their activities began before the mail server took them: {Count}", dropped);
    }

    private Task<Guid[]> findLateOnesAsync(CancellationToken cancelToken)
    {
        var at = now;
        return due(at).Where(m => m.StartsAt <= at).OrderBy(m => m.StartsAt).ThenBy(m => m.Id)
            .Select(m => m.Id).Take(BatchSize).ToArrayAsync(cancelToken);
    }

    /// <summary>Mails that no server is sending and that do not wait for their next try.</summary>
    private IQueryable<OutgoingMail> due(DateTime at) => db.OutgoingMails.Where(m => m.NextAttemptAt <= at);

    private IQueryable<OutgoingMail> sendable(DateTime at) => due(at).Where(m => m.StartsAt > at);
}
