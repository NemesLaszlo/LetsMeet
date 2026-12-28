using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Members.Models.Members.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Members.Controllers;

/// <summary>The pages of the members.</summary>
[ApiController]
[Route("api/members")]
[Authorize(nameof(Permission.Public))]
public class MembersController : ControllerBase
{
    /// <summary>The page of a member.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpGet("{id:guid}")]
    public Task<MemberDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>One's own page.</summary>
    [HttpGet("me")]
    public Task<OwnMemberDTO> GetOwn(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Changes one's own page.</summary>
    [HttpPut("me")]
    public Task<OwnMemberDTO> UpdateOwn([FromBody] UpdateMemberDTO member, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
