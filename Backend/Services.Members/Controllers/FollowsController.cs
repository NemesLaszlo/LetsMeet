using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Members.Models.Follows.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Members.Controllers;

/// <summary>Who follows whom.</summary>
[ApiController]
[Route("api/members/{id:guid}")]
[Authorize(nameof(Permission.Public))]
public class FollowsController : ControllerBase
{
    /// <summary>One page of those who follow the member, newest first.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpGet("followers")]
    public Task<PaginationDTO<FollowedMemberDTO>> ListFollowers(Guid id, [FromQuery] QueryPageDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>One page of those whom the member follows, newest first.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpGet("following")]
    public Task<PaginationDTO<FollowedMemberDTO>> ListFollowing(Guid id, [FromQuery] QueryPageDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Follows the member. Nothing changes when the reader does already.</summary>
    /// <remarks>Errors: CannotFollowSelf, MemberNotFound.</remarks>
    [HttpPut("follow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Follow(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Stops following the member. Nothing changes when the reader does not follow.</summary>
    /// <remarks>Errors: CannotFollowSelf, MemberNotFound.</remarks>
    [HttpDelete("follow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Unfollow(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
