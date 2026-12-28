namespace LetsMeet.Services.Activities.Services;

/// <summary>
/// Activities start at the local time of their place. Small container images come without the data for that, and every activity would then
/// be refused, one by one.
/// </summary>
internal static class TimeZoneCheck
{
    /// <param name="timeZone">One that every complete list has.</param>
    public static IEnumerable<string> Find(string timeZone)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            yield return $"This computer does not know the time zone {timeZone}. On Linux, install the package tzdata.";
    }
}
