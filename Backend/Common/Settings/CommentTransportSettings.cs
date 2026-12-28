namespace LetsMeet.Common.Settings;

/// <summary>
/// The ways of the live comments, one switch for each. Switches and not a list, because an environment variable can add to a list but not
/// make it shorter.
/// </summary>
public class CommentTransportSettings
{
    /// <summary>Default: true.</summary>
    public bool WebSockets { get; set; } = true;

    /// <summary>Default: true.</summary>
    public bool ServerSentEvents { get; set; } = true;

    /// <summary>Default: true.</summary>
    public bool LongPolling { get; set; } = true;

    /// <summary>Those that are on, in the order in which a browser tries them.</summary>
    public IReadOnlyList<CommentTransport> GetEnabled()
    {
        var enabled = new List<CommentTransport>();
        if (WebSockets)
            enabled.Add(CommentTransport.WebSockets);
        if (ServerSentEvents)
            enabled.Add(CommentTransport.ServerSentEvents);
        if (LongPolling)
            enabled.Add(CommentTransport.LongPolling);
        return enabled;
    }
}
