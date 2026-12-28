using LetsMeet.Common.Authorization;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Activities.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Activities.Controllers;

/// <summary>The activities on the page of a member.</summary>
[ApiController]
[Route("api/members/{id:guid}/activities")]
[Authorize(nameof(Permission.Public))]
public class MemberActivitiesController(IActivityListService lists) : ControllerBase
{
    /// <summary>A part of the activities of a member.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpGet]
    public Task<ActivityListDTO> List(Guid id, [FromQuery] QueryMemberActivityDTO query, CancellationToken cancelToken) =>
        lists.ListOfMemberAsync(id, User.GetAccountId(), query, cancelToken);
}
