namespace LetsMeet.Services.Moderation.Models;

/// <summary>How a report ended. The names are stored, so an old one keeps its name for good.</summary>
public enum ReportResolution
{
    /// <summary>It is open.</summary>
    None,

    /// <summary>There was nothing wrong.</summary>
    Dismissed,

    /// <summary>The moderator removed the thing. Its owner can have been a moment faster.</summary>
    Removed,

    /// <summary>The moderator did something else, such as clearing a text.</summary>
    Handled,

    /// <summary>The reported member's account was deleted before anybody looked. Nobody can choose this.</summary>
    AccountDeleted
}
