namespace LetsMeet.Common.Settings;

/// <summary>The fixed limits of the mails about activities.</summary>
public static class MailLimits
{
    /// <summary>How often the attendees of one activity are mailed. After that a change still works, and nobody gets a mail.</summary>
    public const int MaxRounds = 10;
}
