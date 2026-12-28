using LetsMeet.Common.Settings;

namespace LetsMeet.Services.App.Models.DTOs;

/// <summary>How the pages connect to the hub of the comments.</summary>
public class CommentInfoDTO
{
    /// <summary>
    /// The ways that the server allows, in the order to try them. With <c>WebSockets</c> alone the page skips the negotiation, and several
    /// servers need no sticky sessions.
    /// </summary>
    public required IReadOnlyList<CommentTransport> Transports { get; init; }
}
