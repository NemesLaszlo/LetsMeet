namespace LetsMeet.Services.Activities.Services;

/// <summary>Deletes activities, whoever has decided it: the host, a moderator, or a host who deletes the account.</summary>
public interface IActivityRemoval
{
    /// <summary>
    /// Deletes an activity with its attendance and comments. Those who go get a mail, unless it has started or is canceled. When the
    /// context has a transaction it works in that one, otherwise in one of its own.
    /// </summary>
    /// <param name="id">The activity.</param>
    /// <param name="actorId">Who does it, and gets no mail.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <returns>False when there is no such activity any more.</returns>
    Task<bool> RemoveAsync(Guid id, Guid actorId, CancellationToken cancelToken);
}
