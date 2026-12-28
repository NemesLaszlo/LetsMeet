using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>What the host enters, for a new activity and for a change.</summary>
public class SaveActivityDTO : IValidatableObject
{
    [Required, StringLength(ActivityLimits.TitleLength, MinimumLength = 1)]
    public required string Title { get; init; }

    /// <summary>Plain text. Line breaks stay.</summary>
    [Required, StringLength(ActivityLimits.DescriptionLength, MinimumLength = 1)]
    public required string Description { get; init; }

    public required ActivityCategory Category { get; init; }

    [Required, StringLength(ActivityLimits.CityLength, MinimumLength = 1)]
    public required string City { get; init; }

    [Required, StringLength(ActivityLimits.VenueLength, MinimumLength = 1)]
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

    /// <summary>
    /// Finds characters that nobody can see. A title is also the subject of a mail, which has one line. A description has lines, but
    /// PostgreSQL refuses the character zero in every text.
    /// </summary>
    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        foreach (var (name, text) in new[] { (nameof(Title), Title), (nameof(City), City), (nameof(Venue), Venue) })
            if (text.Any(char.IsControl))
                yield return new ValidationResult("The text has to be one line without control characters.", [name]);
        if (Description.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')))
            yield return new ValidationResult("The text has control characters.", [nameof(Description)]);
    }
}
