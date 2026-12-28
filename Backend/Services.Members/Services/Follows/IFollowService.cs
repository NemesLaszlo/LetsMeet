using CommonLibraries;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Members.Models.Follows.DTOs;

namespace LetsMeet.Services.Members.Services.Follows;

/// <summary>Who follows whom.</summary>
public interface IFollowService
{
    /// <summary>One page of those who follow the member, newest first.</summary>
    Task<PaginationDTO<FollowedMemberDTO>> ListFollowersAsync(Guid memberId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken);

    /// <summary>One page of those whom the member follows, newest first.</summary>
    Task<PaginationDTO<FollowedMemberDTO>> ListFollowingAsync(Guid memberId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken);

    /// <summary>The reader follows the member. Does nothing when they do already.</summary>
    Task FollowAsync(Guid memberId, Guid readerId, CancellationToken cancelToken);

    /// <summary>The reader does not follow the member any more. Does nothing when they did not.</summary>
    Task UnfollowAsync(Guid memberId, Guid readerId, CancellationToken cancelToken);
}
