namespace LetsMeet.Common.Settings;

/// <summary>How a browser hears about new comments. The names are those of SignalR.</summary>
public enum CommentTransport
{
    /// <summary>One connection for both directions. The only one that can do without sticky sessions when there are several servers.</summary>
    WebSockets,

    /// <summary>A response that never ends.</summary>
    ServerSentEvents,

    /// <summary>One request after another, each answered when there is something new. Works through every proxy.</summary>
    LongPolling
}
