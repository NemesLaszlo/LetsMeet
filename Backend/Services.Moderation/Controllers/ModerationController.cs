using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Moderation.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Moderation.Controllers;

/// <summary>What moderators see and do. Activities, comments and photos they delete with the same addresses as their owners.</summary>
[ApiController]
[Route("api/moderation")]
[Authorize(nameof(Permission.Moderator))]
public class ModerationController : ControllerBase
{
    /// <summary>What waits for the moderators, for the number in the menu.</summary>
    [HttpGet("summary")]
    public Task<ModerationSummaryDTO> GetSummary(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>One page of the reports, oldest first.</summary>
    [HttpGet("reports")]
    public Task<PaginationDTO<ReportSummaryDTO>> ListReports([FromQuery] QueryReportDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>One report, with what the thing says now.</summary>
    /// <remarks>Errors: ReportNotFound.</remarks>
    [HttpGet("reports/{id:guid}")]
    public Task<ReportDTO> GetReport(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Closes a report, and all other open ones about the same thing.</summary>
    /// <remarks>Errors: ReportNotFound, ReportAlreadyClosed.</remarks>
    [HttpPost("reports/{id:guid}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> CloseReport(Guid id, [FromBody] CloseReportDTO decision, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Clears what a member wrote about themselves.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpDelete("members/{id:guid}/bio")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ClearBio(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
