using System.Buffers;
using System.Globalization;
using LetsMeet.Common;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Turns the time on the clocks of a place into UTC, and back.</summary>
/// <remarks>
/// Zones have the names of the IANA list, because every browser and every server knows them. A Windows server has a list with names of its
/// own, which it would take too, and a browser could not show such an activity.
/// </remarks>
internal static class TimeZones
{
    /// <summary>The form of a local time, the same as that of the field in a browser.</summary>
    public const string LocalFormat = "yyyy-MM-dd'T'HH:mm";

    // On Linux a name is the path of a file.
    private static readonly SearchValues<char> nameCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789/_+-");

    private static readonly Lazy<IReadOnlyList<string>> names = new(() =>
    [
        .. TimeZoneInfo.GetSystemTimeZones()
            .Select(zone => zone.HasIanaId ? zone.Id : TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var name) ? name : null)
            .OfType<string>().Distinct().Order(StringComparer.Ordinal)
    ]);

    /// <summary>The names to choose from. <see cref="ToUtc"/> takes more, such as older names of the same zones.</summary>
    public static IReadOnlyList<string> Names => names.Value;

    /// <summary>The moment at which the clocks of a place show a time.</summary>
    /// <param name="local">In the form <see cref="LocalFormat"/>. When the clocks go back, a time comes twice; this gives the first one.</param>
    /// <param name="timeZone">The time zone of the place.</param>
    /// <exception cref="CommonLibraries.AppException">
    /// <see cref="ErrorCode.InvalidTimeZone"/>; or <see cref="ErrorCode.InvalidLocalTime"/>, for a time that the clocks skip when they go
    /// forward and for a day that is in no calendar.
    /// </exception>
    public static DateTime ToUtc(string local, string timeZone)
    {
        // Whether "europe/budapest" is found depends on the system, and on Linux also on what was looked up before. So it never counts.
        if (timeZone.AsSpan().ContainsAnyExcept(nameCharacters) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone)
            || !zone.HasIanaId || zone.Id != timeZone)
            throw Errors.InvalidTimeZone();
        if (!DateTime.TryParseExact(local, LocalFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) || zone.IsInvalidTime(time))
            throw Errors.InvalidLocalTime();
        // Without this it would be the second one. The larger offset is the one before the clocks go back.
        return zone.IsAmbiguousTime(time)
            ? DateTime.SpecifyKind(time - zone.GetAmbiguousTimeOffsets(time).Max(), DateTimeKind.Utc)
            : TimeZoneInfo.ConvertTimeToUtc(time, zone);
    }

    /// <summary>What the clocks of the place show at a moment.</summary>
    public static string ToLocal(DateTime utc, string timeZone) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById(timeZone)).ToString(LocalFormat, CultureInfo.InvariantCulture);
}
