using LetsMeet.Services.Activities.Models.DTOs;

namespace LetsMeet.Services.Activities.Services;

/// <summary>What a host does with an activity.</summary>
public interface IActivityService
{
    /// <summary>Creates an activity. Its host goes there too.</summary>
    /// <returns>The id.</returns>
    Task<Guid> CreateAsync(Guid hostId, SaveActivityDTO input, CancellationToken cancelToken);

    /// <summary>Changes an activity. A different time or place is mailed to those who go.</summary>
    Task UpdateAsync(Guid id, Guid memberId, SaveActivityDTO input, CancellationToken cancelToken);

    /// <summary>Cancels an activity or takes that back, and mails those who go. Does nothing when it is so already.</summary>
    Task SetCanceledAsync(Guid id, Guid memberId, bool canceled, CancellationToken cancelToken);

    /// <summary>Deletes an activity.</summary>
    /// <param name="id">The activity.</param>
    /// <param name="memberId">Who wants it.</param>
    /// <param name="isModerator">Whether that is a moderator, who can delete those of others.</param>
    /// <param name="cancelToken">Stops the work.</param>
    Task DeleteAsync(Guid id, Guid memberId, bool isModerator, CancellationToken cancelToken);
}
