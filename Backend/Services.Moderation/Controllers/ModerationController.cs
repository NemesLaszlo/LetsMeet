using CommonLibraries;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Services.Moderation.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Moderation.Controllers;

/// <summary>What moderators see and do. Without a report they delete activities, comments and photos with the same addresses as their owners.</summary>
[ApiController]
[Route("api/moderation")]
[Authorize(nameof(Permission.Moderator))]
public class ModerationController(IModerationService moderation, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>What waits for the moderators, for the number in the menu.</summary>
    [HttpGet("summary")]
    public Task<ModerationSummaryDTO> GetSummary(CancellationToken cancelToken) => moderation.GetSummaryAsync(cancelToken);

    /// <summary>One page of the reports, oldest first.</summary>
    [HttpGet("reports")]
    public Task<PaginationDTO<ReportSummaryDTO>> ListReports([FromQuery] QueryReportDTO query, CancellationToken cancelToken) =>
        moderation.ListReportsAsync(query, cancelToken);

    /// <summary>One report, with what the thing says now.</summary>
    /// <remarks>Errors: ReportNotFound.</remarks>
    [HttpGet("reports/{id:guid}")]
    public Task<ReportDTO> GetReport(Guid id, CancellationToken cancelToken) =>
        moderation.GetReportAsync(id, User.GetAccountId(), cancelToken);

    /// <summary>Closes a report, and all other open ones about the same thing.</summary>
    /// <remarks>
    /// Removed also works when the thing is gone by then, for example because its owner was faster. Only administrators close a report about
    /// themselves or something of theirs.
    /// Errors: ReportNotFound, CannotJudgeSelf, ReportAlreadyClosed.
    /// </remarks>
    [HttpPost("reports/{id:guid}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CloseReport(Guid id, [FromBody] CloseReportDTO decision, CancellationToken cancelToken)
    {
        var isAdministrator = (await authorization.AuthorizeAsync(User, nameof(Permission.SuperAdmin))).Succeeded;
        await moderation.CloseReportAsync(id, User.GetAccountId(), isAdministrator, decision.Resolution, cancelToken);
        return NoContent();
    }

    /// <summary>Clears what a member wrote about themselves.</summary>
    /// <remarks>Errors: MemberNotFound.</remarks>
    [HttpDelete("members/{id:guid}/bio")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearBio(Guid id, CancellationToken cancelToken)
    {
        await moderation.ClearBioAsync(id, cancelToken);
        return NoContent();
    }
}
