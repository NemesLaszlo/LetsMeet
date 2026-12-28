using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Members.Controllers;

/// <summary>What LetsMeet knows about the signed-in person.</summary>
[ApiController]
[Route("api/members/me")]
[Authorize(nameof(Permission.Public))]
public class OwnDataController : ControllerBase
{
    /// <summary>A ZIP file with everything that the person has entered.</summary>
    [HttpGet("export")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/zip")]
    public Task<IActionResult> Export(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
