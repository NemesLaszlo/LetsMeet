namespace LetsMeet.Common.Settings;

/// <summary>The fixed limits of comments. What an administrator can change is in <see cref="CommentSettings"/>.</summary>
public static class CommentLimits
{
    public const int BodyLength = 1000;

    /// <summary>How many comments a page shows first.</summary>
    public const int DefaultCount = 50;

    public const int MaxCount = 100;

    /// <summary>How many changes one answer covers. A page that missed more asks again.</summary>
    public const int ChangesCount = 200;

    /// <summary>
    /// The largest message that a browser can send to the hub, in bytes. The only one that there is has a name and an id. SignalR closes
    /// the connection of whoever sends more.
    /// </summary>
    public const int MaxHubMessageSize = 1024;
}
