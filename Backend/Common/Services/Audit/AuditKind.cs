namespace LetsMeet.Common.Services.Audit;

/// <summary>
/// What moderators did, for the audit. The names are stored, so an old one keeps its name for good. An entry holds ids and never a title or
/// a text.
/// </summary>
public enum AuditKind
{
    /// <summary>A moderator deleted the activity of somebody else.</summary>
    ActivityRemoved,

    /// <summary>A moderator removed the comment of somebody else.</summary>
    CommentRemoved,

    /// <summary>A moderator deleted the photo of somebody else.</summary>
    PhotoRemoved,

    /// <summary>A moderator cleared the text on the page of a member.</summary>
    BioCleared,

    /// <summary>A moderator closed a report.</summary>
    ReportClosed
}
