using LetsMeet.Common.Authorization;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Services.Moderation.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Moderation.Controllers;

/// <summary>Reports of the members.</summary>
[ApiController]
[Route("api/reports")]
[Authorize(nameof(Permission.Public))]
public class ReportsController(IReportService reports) : ControllerBase
{
    /// <summary>Reports something. 200 instead of 201: the reader has reported it before, and this is the id of that report.</summary>
    /// <remarks>Errors: CannotReportOwn, ReportTargetNotFound, TooManyReports.</remarks>
    [HttpPost]
    [ProducesResponseType<ReportIdDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ReportIdDTO>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ReportIdDTO>> Create([FromBody] CreateReportDTO report, CancellationToken cancelToken)
    {
        var saved = await reports.CreateAsync(User.GetAccountId(), report, cancelToken);
        return StatusCode(saved.IsNew ? StatusCodes.Status201Created : StatusCodes.Status200OK, new ReportIdDTO { Id = saved.Id });
    }
}
