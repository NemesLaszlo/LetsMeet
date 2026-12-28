namespace LetsMeet.Services.Email.Services.Texts;

/// <summary>Makes links to the pages. The router of the frontend has the same paths.</summary>
/// <param name="publicUrl">
/// <c>HttpSettings:PublicUrl</c>. Never the address of a request: whoever sends the request chooses that one, and could so put a link to a
/// page of their own into a mail.
/// </param>
internal sealed class MailLinks(string publicUrl)
{
    private readonly string _start = asBrowsersWrite(new Uri(publicUrl)).TrimEnd('/');

    /// <summary>The list of all activities.</summary>
    public string Activities => $"{_start}/activities";

    /// <summary>The page on which a member switches these mails off.</summary>
    public string Account => $"{_start}/account";

    public string Activity(Guid id) => $"{Activities}/{id}";

    // Without accents in the host, because some mail programs end a link at the first one.
    private static string asBrowsersWrite(Uri address) => new UriBuilder(address) { Host = address.IdnHost }.Uri.AbsoluteUri;
}
