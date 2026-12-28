using System.ComponentModel.DataAnnotations;

namespace LetsMeet.Common.Settings;

/// <summary>
/// The section <c>ActivitySettings</c>. Read it through <c>IOptionsMonitor</c> each time a value is needed, and keep none: an administrator
/// will be able to change it while the application runs.
/// </summary>
/// <remarks>The rules are on the properties, so that every way to change a value checks the same ones.</remarks>
public class ActivitySettings
{
    public const string Section = "ActivitySettings";

    /// <summary>How many activities a member can create in 24 hours, from 1 to 100. Default: 10.</summary>
    [Range(1, 100, ErrorMessage = $"{Section}:{nameof(MaxPerDay)} has to be a number from 1 to 100.")]
    public int MaxPerDay { get; set; } = 10;
}
