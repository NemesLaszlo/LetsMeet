namespace LetsMeet.Common.Settings;

/// <summary>The fixed limits of the mails about activities.</summary>
public static class MailLimits
{
    /// <summary>How often the attendees of one activity are mailed. After that a change still works, and nobody gets a mail.</summary>
    public const int MaxRounds = 10;

    /// <summary>How often a mail is tried. After that it is dropped.</summary>
    public const int MaxAttempts = 5;

    /// <summary>The time to the next try. A server that has taken a mail has this long to send it.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);
}
