using System.Net;
using LetsMeet.Services.Email.Models;

namespace LetsMeet.Services.Email.Services.Texts;

/// <summary>
/// Writes a mail once and gives it back as text and as simple HTML, so the two cannot say different things. It encodes all texts for the
/// HTML.
/// </summary>
/// <remarks>
/// The light colors stand at each element, because many mail programs drop everything in the head. Those that know a dark mode read the
/// styles there, which need "!important" to win over the ones at the element. There are no pictures: a program would ask before it loads them,
/// and whoever offers them would learn who reads the mail.
/// </remarks>
internal sealed class MailText
{
    private const string DarkMode = """
        @media (prefers-color-scheme: dark) {
        .page { background: #141517 !important; }
        .card { background: #1f2023 !important; border-color: #35373c !important; color: #e4e6ea !important; }
        .quiet, .quiet a { color: #a3a8b1 !important; }
        .button { background: #394ea6 !important; }
        .neutral { color: #99a8de !important; }
        .good { color: #6cc5c8 !important; }
        .bad { color: #ec9aa2 !important; }
        }
        """;

    // One entry for each block. An empty line stands between two blocks of the text.
    private readonly List<string> _text = [];
    private readonly List<string> _html = [];

    /// <summary>
    /// The news in a few words, what it is about, and a line with details. The title is the text of a member, so it stands alone in its line and
    /// runs in the direction of its own script.
    /// </summary>
    public MailText Heading(string news, MailTone tone, string title, string details)
    {
        var name = OneLine.Of(title);
        var (kind, color) = tone switch
        {
            MailTone.Good => ("good", "#147377"),
            MailTone.Bad => ("bad", "#b32634"),
            _ => ("neutral", "#394ea6")
        };

        return add($"{news}\n\n{name}\n{details}\n", $"""
            <p class="{kind}" style="margin:0 0 8px;font-size:14px;font-weight:600;color:{color}">{encode(news)}</p>
            <h1 dir="auto" style="margin:0 0 4px;font-size:20px;line-height:1.3;font-weight:600">{encode(name)}</h1>
            <p class="quiet" style="margin:0 0 20px;color:#5c636e">{encode(details)}</p>

            """);
    }

    /// <summary>A few sentences.</summary>
    public MailText Paragraph(string text) => add($"{text}\n", $"<p style=\"margin:0 0 20px\">{encode(text)}</p>\n");

    /// <summary>The page to go on with.</summary>
    public MailText Link(string label, string url) => add($"{label}: {url}\n", $"""
        <p style="margin:0"><a class="button" href="{encode(url)}" style="display:inline-block;padding:10px 18px;border-radius:6px;background:#182a73;color:#ffffff;font-weight:600;text-decoration:none">{encode(label)}</a></p>

        """);

    /// <summary>Ends the mail with the name of the application, why the reader gets it, and a last link.</summary>
    public EmailMessage Build(string to, string subject, string application, string why, string linkLabel, string linkUrl)
    {
        // "-- ", with its space, is the sign for mail programs that the message is over.
        var textEnd = $"-- \n{application}\n{why}\n{linkLabel}: {linkUrl}\n";

        return new(to, subject, string.Join('\n', _text.Append(textEnd)), $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="color-scheme" content="light dark">
            <meta name="supported-color-schemes" content="light dark">
            <title>{encode(subject)}</title>
            <style>
            {DarkMode}
            </style>
            </head>
            <body class="page" style="margin:0;padding:0;background:#f3f4f6">
            <div class="page" style="padding:24px 12px;background:#f3f4f6;font-family:-apple-system,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;line-height:1.5">
            <div class="card" style="max-width:520px;margin:0 auto;padding:24px;border:1px solid #dfe2e6;border-radius:8px;background:#ffffff;color:#23262b;overflow-wrap:anywhere">
            {string.Concat(_html)}</div>
            <p class="quiet" style="max-width:520px;margin:16px auto 0;padding:0 24px;font-size:13px;color:#5c636e">{encode(application)}. {encode(why)}<br>
            <a href="{encode(linkUrl)}" style="color:#5c636e">{encode(linkLabel)}</a></p>
            </div>
            </body>
            </html>

            """.ReplaceLineEndings("\n"));
    }

    private MailText add(string text, string html)
    {
        _text.Add(text);
        _html.Add(html);
        return this;
    }

    private static string encode(string text) => WebUtility.HtmlEncode(text);
}
