using CommonLibraries;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Activities.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Activities.Controllers;

/// <summary>The activities, and who goes. An activity whose host is not visible answers as if there were none.</summary>
[ApiController]
[Route("api/activities")]
[Authorize(nameof(Permission.Public))]
public class ActivitiesController(IActivityListService lists, IActivityService activities, IAttendanceService attendance,
    IAuthorizationService authorization) : ControllerBase
{
    /// <summary>A part of the list of activities, in the order of their start.</summary>
    [HttpGet]
    public Task<ActivityListDTO> List([FromQuery] QueryActivityDTO query, CancellationToken cancelToken) =>
        lists.ListAsync(User.GetAccountId(), query, cancelToken);

    /// <summary>One activity.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet("{id:guid}")]
    public Task<ActivityDTO> Get(Guid id, CancellationToken cancelToken) => lists.GetAsync(id, User.GetAccountId(), cancelToken);

    /// <summary>One page of those who go, the host first.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet("{id:guid}/attendees")]
    public Task<PaginationDTO<AttendeeDTO>> ListAttendees(Guid id, [FromQuery] QueryPageDTO query, CancellationToken cancelToken) =>
        attendance.ListAsync(id, User.GetAccountId(), query, cancelToken);

    /// <summary>Creates an activity. The reader is its host and goes there.</summary>
    /// <remarks>Errors: InvalidTimeZone, InvalidLocalTime, StartInPast, TooManyActivities.</remarks>
    [HttpPost]
    [ProducesResponseType<ActivityDTO>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ActivityDTO>> Create([FromBody] SaveActivityDTO activity, CancellationToken cancelToken)
    {
        var id = await activities.CreateAsync(User.GetAccountId(), activity, cancelToken);
        return CreatedAtAction(nameof(Get), new { id }, await Get(id, cancelToken));
    }

    /// <summary>Changes one's own activity. Those who go get a mail when its time or place is another one.</summary>
    /// <remarks>Errors: InvalidTimeZone, InvalidLocalTime, StartInPast, NotHost, ActivityNotFound, ActivityCanceled, ActivityStarted.</remarks>
    [HttpPut("{id:guid}")]
    public async Task<ActivityDTO> Update(Guid id, [FromBody] SaveActivityDTO activity, CancellationToken cancelToken)
    {
        await activities.UpdateAsync(id, User.GetAccountId(), activity, cancelToken);
        return await Get(id, cancelToken);
    }

    /// <summary>Cancels one's own activity, and mails those who go. Nothing changes when it is canceled already.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound, ActivityStarted.</remarks>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActivityDTO> Cancel(Guid id, CancellationToken cancelToken)
    {
        await activities.SetCanceledAsync(id, User.GetAccountId(), canceled: true, cancelToken);
        return await Get(id, cancelToken);
    }

    /// <summary>Takes the cancellation back, and mails those who go. Nothing changes when it is not canceled.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound, ActivityStarted.</remarks>
    [HttpPost("{id:guid}/reactivate")]
    public async Task<ActivityDTO> Reactivate(Guid id, CancellationToken cancelToken)
    {
        await activities.SetCanceledAsync(id, User.GetAccountId(), canceled: false, cancelToken);
        return await Get(id, cancelToken);
    }

    /// <summary>Deletes one's own activity with its comments. Moderators can delete every activity.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound.</remarks>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancelToken)
    {
        var isModerator = (await authorization.AuthorizeAsync(User, nameof(Permission.Moderator))).Succeeded;
        await activities.DeleteAsync(id, User.GetAccountId(), isModerator, cancelToken);
        return NoContent();
    }

    /// <summary>The reader goes. Nothing changes when the reader does already.</summary>
    /// <remarks>Errors: ActivityNotFound, ActivityCanceled, ActivityStarted.</remarks>
    [HttpPut("{id:guid}/attendance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Join(Guid id, CancellationToken cancelToken)
    {
        await attendance.JoinAsync(id, User.GetAccountId(), cancelToken);
        return NoContent();
    }

    /// <summary>The reader does not go any more. Nothing changes when the reader did not go.</summary>
    /// <remarks>Errors: ActivityNotFound, HostCannotLeave, ActivityStarted.</remarks>
    [HttpDelete("{id:guid}/attendance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Leave(Guid id, CancellationToken cancelToken)
    {
        await attendance.LeaveAsync(id, User.GetAccountId(), cancelToken);
        return NoContent();
    }
}
