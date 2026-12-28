using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Models;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>What the host enters, for a new activity and for a change.</summary>
public class SaveActivityDTO
{
    [Required, StringLength(ActivityLimits.TitleLength, MinimumLength = 1), PlainText(OneLine = true)]
    public required string Title { get; init; }

    /// <summary>Plain text. Line breaks stay.</summary>
    [Required, StringLength(ActivityLimits.DescriptionLength, MinimumLength = 1), PlainText]
    public required string Description { get; init; }

    public required ActivityCategory Category { get; init; }

    [Required, StringLength(ActivityLimits.CityLength, MinimumLength = 1), PlainText(OneLine = true)]
    public required string City { get; init; }

    [Required, StringLength(ActivityLimits.VenueLength, MinimumLength = 1), PlainText(OneLine = true)]
    public required string Venue { get; init; }

    /// <summary>
    /// The start on the clocks of the place, such as <c>2027-06-18T18:00</c>. The server turns it into UTC. A time that exists twice, because
    /// the clocks go back, means the first one.
    /// </summary>
    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$", ErrorMessage = "The time has the form 2027-06-18T18:00.")]
    public required string StartsAtLocal { get; init; }

    /// <summary>The time zone of the place, one of <c>/api/app/time-zones</c>.</summary>
    [Required, StringLength(ActivityLimits.TimeZoneLength, MinimumLength = 1)]
    public required string TimeZone { get; init; }
}
