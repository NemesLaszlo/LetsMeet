using System.Globalization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Email.Models;

namespace LetsMeet.Services.Email.Services.Texts;

/// <summary>What the mails about activities say. They have only what the row holds, because the activity can be gone by then.</summary>
internal sealed class ActivityMailText(MailLinks links)
{
    public EmailMessage Write(OutgoingMail mail, string address) => mail.Kind switch
    {
        OutgoingMailKind.Canceled => write(mail, address, "Canceled", MailTone.Bad,
            "The host canceled this activity, so it does not take place.",
            "Open the activity", links.Activity(mail.ActivityId)),

        OutgoingMailKind.Reactivated => write(mail, address, "Takes place after all", MailTone.Good,
            "The host took the cancellation back. You are still on the list. If you cannot come any more, please leave the activity on its page.",
            "Open the activity", links.Activity(mail.ActivityId)),

        OutgoingMailKind.Changed => write(mail, address, "New time or place", MailTone.Neutral,
            "The host changed the time or the place. Above is the time that counts now. The place is on the page of the activity.",
            "See the place", links.Activity(mail.ActivityId)),

        // The page of the activity is gone, so the link leads to the others.
        OutgoingMailKind.Removed => write(mail, address, "Removed", MailTone.Bad,
            "This activity was removed, so it does not take place.",
            "Find another activity", links.Activities),

        _ => throw new ArgumentOutOfRangeException(nameof(mail), mail.Kind, null)
    };

    private EmailMessage write(OutgoingMail mail, string address, string news, MailTone tone, string sentences, string linkLabel, string linkUrl) =>
        new MailText()
            .Heading(news, tone, mail.Title, describeStart(mail.StartsAt, mail.TimeZone))
            .Paragraph(sentences)
            .Link(linkLabel, linkUrl)
            .Build(address, $"{news}: {OneLine.Inside(mail.Title)}", ApplicationInfo.Name,
                "You get this mail because you wanted to take part.", "Turn off mails about activities", links.Account);

    /// <summary>"Thursday, January 14, 2027, 6:00 PM, New York time", as the pages write it.</summary>
    private static string describeStart(DateTime startsAt, string timeZone)
    {
        // A server whose list of time zones is older than that of the one that took the activity still tells the right moment.
        if (timeZone == "UTC" || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone))
            return $"{format(startsAt)}, UTC";

        var place = timeZone.Split('/')[^1].Replace('_', ' ');
        return $"{format(TimeZoneInfo.ConvertTimeFromUtc(startsAt, zone))}, {place} time";
    }

    private static string format(DateTime time) => time.ToString("dddd, MMMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture);
}
