using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Email.Services.Texts;

namespace LetsMeet.Tests.Email;

/// <summary>What the mails about activities say.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class ActivityMailTextTests
{
    private const string Address = "https://meet.example.com";

    // Tags, an entity, both quotes, all kinds of line breaks, and signs that turn the direction.
    private const string Nasty = "<img src=x onerror=alert(1)>\r\nBcc: eve@example.com\u2028&amp; \"it's\"\u202E\u0085end\u2069\t";
    private const string NastyInOneLine = "<img src=x onerror=alert(1)> Bcc: eve@example.com &amp; \"it's\" end";

    [Test]
    public void A_canceled_activity_is_there_in_full()
    {
        var row = MailCalls.Row(Guid.NewGuid(), startsAt: new(2027, 6, 18, 16, 0, 0, DateTimeKind.Utc));
        var mail = write(row);
        Assert.That((mail.To, mail.Subject), Is.EqualTo(("ada@example.com", "Canceled: Coffee by the river")));
        Assert.That(mail.Text, Is.EqualTo($"""
            Canceled

            Coffee by the river
            Friday, June 18, 2027, 6:00 PM, Budapest time

            The host canceled this activity, so it does not take place.

            Open the activity: {Address}/activities/{row.ActivityId}

            {"-- "}
            LetsMeet
            You get this mail because you wanted to take part.
            Turn off mails about activities: {Address}/account

            """.ReplaceLineEndings("\n")));
        foreach (var part in new[]
        {
            "Coffee by the river</h1>", "Friday, June 18, 2027, 6:00 PM, Budapest time", "so it does not take place.",
            $"href=\"{Address}/activities/{row.ActivityId}\"", $"href=\"{Address}/account\""
        })
            Assert.That(mail.Html, Does.Contain(part));
    }

    [TestCase(OutgoingMailKind.Reactivated, "Takes place after all", "You are still on the list", true)]
    [TestCase(OutgoingMailKind.Changed, "New time or place", "The place is on the page", true)]
    [TestCase(OutgoingMailKind.Removed, "Removed", "does not take place", false)]
    public void Each_kind_says_what_happened(OutgoingMailKind kind, string news, string sentence, bool hasPage)
    {
        var row = MailCalls.Row(Guid.NewGuid(), kind: kind);
        var mail = write(row);
        Assert.That(mail.Subject, Is.EqualTo($"{news}: Coffee by the river"));
        foreach (var text in new[] { mail.Text, mail.Html! })
        {
            Assert.That(text, Does.Contain(news).And.Contain(sentence).And.Contain($"{Address}/activities"));
            Assert.That(text.Contains($"{row.ActivityId}"), Is.EqualTo(hasPage), "a link to a page that is gone helps nobody");
        }
    }

    [Test]
    public void Every_kind_has_a_text()
    {
        foreach (var kind in Enum.GetValues<OutgoingMailKind>())
            Assert.That(write(MailCalls.Row(Guid.NewGuid(), kind: kind)).Subject, Is.Not.Empty);
    }

    [Test]
    public void A_title_can_neither_add_markup_nor_lines()
    {
        var mail = write(MailCalls.Row(Guid.NewGuid(), Nasty));
        Assert.That(mail.Subject, Is.EqualTo($"Canceled: {NastyInOneLine}"));
        Assert.That(mail.Text.Split('\n'), Has.One.EqualTo(NastyInOneLine));
        Assert.That(mail.Html, Does.Not.Contain("<img").And.Contain(">&lt;img src=x onerror=alert(1)&gt; Bcc: eve@example.com &amp;amp; &quot;it&#39;s&quot; end</h1>"));
    }

    [TestCase("قهوة على النهر")]
    [TestCase("קפה ליד הנהר (2)")]
    public void A_title_from_right_to_left_does_not_turn_the_subject(string title)
    {
        var mail = write(MailCalls.Row(Guid.NewGuid(), title));
        Assert.That(mail.Subject, Is.EqualTo($"Canceled: \u2068{title}\u2069"));
        Assert.That(mail.Text.Split('\n'), Has.One.EqualTo(title), "alone in its line it needs nothing");
        Assert.That(mail.Html, Does.Match($"<h1 dir=\"auto\"[^>]*>{System.Text.RegularExpressions.Regex.Escape(System.Net.WebUtility.HtmlEncode(title))}</h1>"));
    }

    [TestCase("Crème brûlée 🍮 👩‍🍳")]
    [TestCase("コーヒー")]
    public void Any_other_script_stays_as_it_is(string title) =>
        Assert.That(write(MailCalls.Row(Guid.NewGuid(), title)).Subject, Is.EqualTo($"Canceled: {title}"));

    [TestCase("America/New_York", "Wednesday, January 13, 2027, 7:30 PM, New York time")]
    [TestCase("America/Argentina/Buenos_Aires", "Wednesday, January 13, 2027, 9:30 PM, Buenos Aires time")]
    [TestCase("Asia/Kolkata", "Thursday, January 14, 2027, 6:00 AM, Kolkata time")]
    [TestCase("UTC", "Thursday, January 14, 2027, 12:30 AM, UTC")]
    [TestCase("Moon/Tranquility_Base", "Thursday, January 14, 2027, 12:30 AM, UTC")] // another server knew it
    public void The_time_is_that_of_the_place(string zone, string text)
    {
        var row = new OutgoingMail
        {
            ToAccountId = Guid.NewGuid(),
            ActivityId = Guid.NewGuid(),
            Kind = OutgoingMailKind.Changed,
            Title = "Coffee",
            StartsAt = new(2027, 1, 14, 0, 30, 0, DateTimeKind.Utc),
            TimeZone = zone,
            NextAttemptAt = default,
            CreatedAt = default
        };
        Assert.That(write(row).Text, Does.Contain($"\n{text}\n"));
    }

    [TestCase("https://meet.example.com", "https://meet.example.com/account")]
    [TestCase("https://meet.example.com/", "https://meet.example.com/account")]
    [TestCase("https://example.com/meet/", "https://example.com/meet/account")]
    [TestCase("http://Meet.Example.com:8080", "http://meet.example.com:8080/account")]
    [TestCase("https://bücher.example.com", "https://xn--bcher-kva.example.com/account")]
    public void A_link_begins_with_the_public_address(string publicUrl, string link) => Assert.That(new MailLinks(publicUrl).Account, Is.EqualTo(link));

    [Test]
    public void Nothing_is_loaded_from_elsewhere() =>
        Assert.That(write(MailCalls.Row(Guid.NewGuid())).Html, Does.Not.Contain("src=").And.Not.Contain("url(").And.Not.Contain("<link").And.Not.Contain("@import"));

    private static EmailMessage write(OutgoingMail row) => new ActivityMailText(new MailLinks(Address)).Write(row, "ada@example.com");
}
