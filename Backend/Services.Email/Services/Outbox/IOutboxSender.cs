namespace LetsMeet.Services.Email.Services.Outbox;

/// <summary>Sends the mails about activities that wait.</summary>
public interface IOutboxSender
{
    /// <summary>
    /// Sends every mail that is due, and drops those about an activity that has begun. All servers can do it at the same moment: each mail
    /// is sent by the one that takes it.
    /// </summary>
    /// <remarks>
    /// A mail comes twice when a server dies after the mail server took it and before its row is deleted. The other order of these two steps
    /// would lose the mail instead, and that does more harm.
    /// </remarks>
    Task SendDueAsync(CancellationToken cancelToken);
}
