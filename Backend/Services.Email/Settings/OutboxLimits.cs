namespace LetsMeet.Services.Email.Settings;

/// <summary>The fixed times of the mails that wait.</summary>
internal static class OutboxLimits
{
    /// <summary>
    /// The waits after a mail that the mail server refused. A full mailbox or a limit of the provider is often fine again a day later. When
    /// the mail is refused once more after the last wait, it is dropped.
    /// </summary>
    public static readonly IReadOnlyList<TimeSpan> RetryWaits =
        [TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), TimeSpan.FromHours(6), TimeSpan.FromDays(1)];

    /// <summary>How long a server waits after the mail server did not work at all. This counts as a try for no mail.</summary>
    public static readonly TimeSpan OutageWait = TimeSpan.FromMinutes(5);

    /// <summary>How long a server that has taken a mail has it for itself. After that another one takes it, because the first may be gone.</summary>
    public static readonly TimeSpan ClaimTime = TimeSpan.FromMinutes(10);

    /// <summary>How long one try can take. It is shorter than the claim: otherwise another server sends what this one is still sending.</summary>
    public static readonly TimeSpan LongestTry = TimeSpan.FromMinutes(2);

    /// <summary>How often a mail is tried. After that it is dropped.</summary>
    public static int MaxAttempts => RetryWaits.Count + 1;
}
