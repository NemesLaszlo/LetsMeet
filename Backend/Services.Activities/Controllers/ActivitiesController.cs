using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Activities.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Activities.Controllers;

/// <summary>The activities, and who goes. An activity whose host is not visible answers as if there were none.</summary>
[ApiController]
[Route("api/activities")]
[Authorize(nameof(Permission.Public))]
public class ActivitiesController : ControllerBase
{
    /// <summary>A part of the list of activities, in the order of their start.</summary>
    [HttpGet]
    public Task<ActivityListDTO> List([FromQuery] QueryActivityDTO query, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>One activity.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet("{id:guid}")]
    public Task<ActivityDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>One page of those who go, the host first.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet("{id:guid}/attendees")]
    public Task<PaginationDTO<AttendeeDTO>> ListAttendees(Guid id, [FromQuery] QueryPageDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Creates an activity. The reader is its host and goes there.</summary>
    /// <remarks>Errors: InvalidTimeZone, InvalidLocalTime, StartInPast, TooManyActivities.</remarks>
    [HttpPost]
    [ProducesResponseType<ActivityDTO>(StatusCodes.Status201Created)]
    public Task<ActionResult<ActivityDTO>> Create([FromBody] SaveActivityDTO activity, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Changes one's own activity. Those who go get a mail when its time or place is another one.</summary>
    /// <remarks>Errors: InvalidTimeZone, InvalidLocalTime, StartInPast, NotHost, ActivityNotFound, ActivityCanceled, ActivityStarted.</remarks>
    [HttpPut("{id:guid}")]
    public Task<ActivityDTO> Update(Guid id, [FromBody] SaveActivityDTO activity, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Cancels one's own activity, and mails those who go. Nothing changes when it is canceled already.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound, ActivityStarted.</remarks>
    [HttpPost("{id:guid}/cancel")]
    public Task<ActivityDTO> Cancel(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Takes the cancellation back, and mails those who go. Nothing changes when it is not canceled.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound, ActivityStarted.</remarks>
    [HttpPost("{id:guid}/reactivate")]
    public Task<ActivityDTO> Reactivate(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Deletes one's own activity with its comments. Moderators can delete every activity.</summary>
    /// <remarks>Errors: NotHost, ActivityNotFound.</remarks>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>The reader goes. Nothing changes when the reader does already.</summary>
    /// <remarks>Errors: ActivityNotFound, ActivityCanceled, ActivityStarted.</remarks>
    [HttpPut("{id:guid}/attendance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Join(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>The reader does not go any more. Nothing changes when the reader did not go.</summary>
    /// <remarks>Errors: ActivityNotFound, HostCannotLeave, ActivityStarted.</remarks>
    [HttpDelete("{id:guid}/attendance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Leave(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
