using LetsMeet.Common.Services.Maintenance;
using LetsMeet.Services.Email.Settings;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Services.Email.Services.Outbox;

/// <summary>
/// Remembers that the mail server did not work. Otherwise each mail that waits would try it again, and write that into the log. Every server
/// of the application finds out by itself, and only its job asks here, one run after the other.
/// </summary>
internal sealed class MailServerState(TimeProvider time, ILogger<MailServerState> log)
{
    private readonly LogLimit _limit = new(TimeSpan.FromHours(1), time);
    private long? _failedAt;
    private bool _isInLog;

    /// <summary>True for a while after a failure. Nobody needs to try it then.</summary>
    public bool IsAway => _failedAt is { } at && time.GetElapsedTime(at) < OutboxLimits.OutageWait;

    public void NoteFailure(string reason)
    {
        _failedAt = time.GetTimestamp();

        if (!_limit.MayWrite())
            return;

        _isInLog = true;
        log.LogWarning("The mail server does not take mails: {Reason}. No mail is lost: they are tried again every {Minutes} minutes, until their "
            + "activity begins. Check EmailSettings and the mail server. This line comes once an hour at most", reason, OutboxLimits.OutageWait.TotalMinutes);
    }

    public void NoteSuccess()
    {
        _failedAt = null;

        if (!_isInLog)
            return;

        _isInLog = false;
        log.LogInformation("The mail server takes mails again");
    }
}
