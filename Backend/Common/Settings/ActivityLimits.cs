namespace LetsMeet.Common.Settings;

/// <summary>The fixed limits of activities. What an administrator can change is in <see cref="ActivitySettings"/>.</summary>
public static class ActivityLimits
{
    public const int TitleLength = 100;

    public const int DescriptionLength = 4000;

    public const int CityLength = 100;

    public const int VenueLength = 200;

    /// <summary>The longest name in the IANA list has 32 characters today.</summary>
    public const int TimeZoneLength = 64;

    /// <summary>How much of the description a list shows.</summary>
    public const int ExcerptLength = 150;

    /// <summary>How many attendees a list shows for each activity.</summary>
    public const int AttendeesInList = 5;
}
