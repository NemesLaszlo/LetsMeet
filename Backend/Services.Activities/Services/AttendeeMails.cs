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
    /// <remarks>Belongs into the transaction of the change, behind <see cref="ActivityLock.LockAsync"/>: rounds then follow each other.</remarks>
    /// <param name="activity">The activity as it is after the change.</param>
    /// <param name="kind">What happened.</param>
    /// <param name="actorId">Who did it.</param>
    /// <param name="cancelToken">Stops the work.</param>
    public async Task WriteRoundAsync(Activity activity, OutgoingMailKind kind, Guid actorId, CancellationToken cancelToken)
    {
        if (!sender.IsEnabled)
            return;
        var receivers = await db.Attendances.Where(a => a.ActivityId == activity.Id && a.MemberId != actorId).Select(a => a.MemberId)
            .ToListAsync(cancelToken);
        // Only a round that somebody gets counts. After the last one a host can still change the activity, but fills no mailbox any more.
        if (receivers.Count > 0 && await db.Activities.Where(a => a.Id == activity.Id && a.MailRounds < MailLimits.MaxRounds)
                .ExecuteUpdateAsync(a => a.SetProperty(x => x.MailRounds, x => x.MailRounds + 1), cancelToken) == 0)
            return;
        await mails.OutgoingMails.Where(m => m.ActivityId == activity.Id).ExecuteDeleteAsync(cancelToken);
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
}
