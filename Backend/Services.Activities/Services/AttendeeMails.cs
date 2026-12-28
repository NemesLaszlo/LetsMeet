using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Email;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Email.Services;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Tells those who go to an activity what happened to it. A job sends the mails later.</summary>
internal sealed class AttendeeMails(IActivitiesDbContext db, IEmailDbContext mails, IEmailSender sender, TimeProvider time)
{
    /// <summary>
    /// Writes a mail to everybody who goes, except the person who did it. Mails about this activity that still wait are replaced, because
    /// they say what is not true any more. Without a mail server it does nothing.
    /// </summary>
    /// <remarks>Belongs into the transaction of the change, behind <see cref="ActivityLock.LockActivityAsync"/>: rounds then follow each other.</remarks>
    /// <param name="activity">The activity as it is after the change.</param>
    /// <param name="kind">What happened.</param>
    /// <param name="actorId">Who did it, and gets no mail.</param>
    /// <param name="cancelToken">Stops the work.</param>
    public async Task WriteRoundAsync(Activity activity, OutgoingMailKind kind, Guid actorId, CancellationToken cancelToken)
    {
        if (!sender.IsEnabled)
            return;

        // 1. Find those who go.
        var receivers = await db.Attendances.Where(a => a.ActivityId == activity.Id && a.MemberId != actorId).Select(a => a.MemberId)
            .ToListAsync(cancelToken);

        // 2. Count the round, if somebody gets it. After the last one a host can still change the activity, but fills no mailbox any more.
        if (receivers.Count > 0)
        {
            var isCounted = await countRoundAsync(activity.Id, cancelToken);
            if (!isCounted)
                return;
        }

        // 3. Delete those that still wait. Their ids are read first, and the rows are deleted by them, as the job that sends them does. Both then
        // lock the rows in the same way, so that they do not wait for each other.
        var waiting = await mails.OutgoingMails.Where(m => m.ActivityId == activity.Id).Select(m => m.Id).ToListAsync(cancelToken);
        await mails.OutgoingMails.Where(m => waiting.Contains(m.Id)).ExecuteDeleteAsync(cancelToken);

        // 4. Write the new ones.
        var now = time.GetUtcNow().UtcDateTime;
        mails.OutgoingMails.AddRange(receivers.Select(receiver => new OutgoingMail
        {
            ToAccountId = receiver,
            ActivityId = activity.Id,
            Kind = kind,
            Title = activity.Title,
            StartsAt = activity.StartsAt,
            TimeZone = activity.TimeZone,
            NextAttemptAt = now,
            CreatedAt = now
        }));
        await mails.SaveChangesAsync(cancelToken);
    }

    private async Task<bool> countRoundAsync(Guid activityId, CancellationToken cancelToken)
    {
        var changed = await db.Activities.Where(a => a.Id == activityId && a.MailRounds < MailLimits.MaxRounds)
            .ExecuteUpdateAsync(a => a.SetProperty(x => x.MailRounds, x => x.MailRounds + 1), cancelToken);
        return changed > 0;
    }
}
