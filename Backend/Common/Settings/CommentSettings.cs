using System.ComponentModel.DataAnnotations;

namespace LetsMeet.Common.Settings;

/// <summary>
/// The section <c>CommentSettings</c>. Read <see cref="MaxPerMinute"/> through <c>IOptionsMonitor</c> each time it is needed: an
/// administrator will be able to change it while the application runs. <see cref="Transports"/> counts from the start on.
/// </summary>
/// <remarks>The rules are on the properties, so that every way to change a value checks the same ones.</remarks>
public class CommentSettings
{
    public const string Section = "CommentSettings";

    /// <summary>How many comments a member can write in a minute, from 1 to 60. Default: 10.</summary>
    [Range(1, 60, ErrorMessage = $"{Section}:{nameof(MaxPerMinute)} has to be a number from 1 to 60.")]
    public int MaxPerMinute { get; set; } = 10;

    /// <summary>How new comments reach the browsers.</summary>
    [CustomValidation(typeof(CommentSettings), nameof(CheckTransports))]
    public CommentTransportSettings Transports { get; set; } = new();

    // The attribute above only finds public methods.
    public static ValidationResult? CheckTransports(CommentTransportSettings transports) => transports.GetEnabled().Count > 0
        ? ValidationResult.Success
        : new($"{Section}:{nameof(Transports)} switches all three off, but new comments need at least one way to the browsers.", [nameof(Transports)]);
}
