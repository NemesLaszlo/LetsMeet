using CommonLibraries;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Activities.Models.DTOs;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Who goes to an activity.</summary>
public interface IAttendanceService
{
    /// <summary>One page of those who go, the host first and then in the order in which they joined.</summary>
    Task<PaginationDTO<AttendeeDTO>> ListAsync(Guid activityId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken);

    /// <summary>The member goes. Does nothing when the member does already, whatever happened to the activity since.</summary>
    Task JoinAsync(Guid activityId, Guid memberId, CancellationToken cancelToken);

    /// <summary>The member does not go any more. Does nothing when the member did not go.</summary>
    Task LeaveAsync(Guid activityId, Guid memberId, CancellationToken cancelToken);
}
