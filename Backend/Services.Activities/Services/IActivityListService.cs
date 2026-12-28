using LetsMeet.Services.Activities.Models.DTOs;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Reads activities for the pages.</summary>
public interface IActivityListService
{
    /// <summary>One activity with everything about it.</summary>
    Task<ActivityDTO> GetAsync(Guid id, Guid readerId, CancellationToken cancelToken);

    /// <summary>A part of all activities, in the order of their start.</summary>
    Task<ActivityListDTO> ListAsync(Guid readerId, QueryActivityDTO query, CancellationToken cancelToken);

    /// <summary>A part of the activities of a member.</summary>
    Task<ActivityListDTO> ListOfMemberAsync(Guid memberId, Guid readerId, QueryMemberActivityDTO query, CancellationToken cancelToken);
}
