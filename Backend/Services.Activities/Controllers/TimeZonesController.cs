using LetsMeet.Common.Authorization;
using LetsMeet.Services.Activities.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Activities.Controllers;

/// <summary>The time zones that an activity can have.</summary>
[ApiController]
[Route("api/app/time-zones")]
[Authorize(nameof(Permission.Public))]
public class TimeZonesController : ControllerBase
{
    /// <summary>Their names in the IANA list, such as <c>America/New_York</c>.</summary>
    [HttpGet]
    public IReadOnlyList<string> List() => TimeZones.Names;
}
