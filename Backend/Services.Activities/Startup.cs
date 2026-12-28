using LetsMeet.Common.Services.OwnData;
using LetsMeet.Services.Activities.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Activities;

public static class StartupExtensions
{
    /// <summary>
    /// Registers the activities, attending them, and the time zones. Needs the members, and the table of the mails that wait.
    /// </summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddActivities<TDb>(this IServiceCollection services) where TDb : IActivitiesDbContext
    {
        // The tables
        services.AddScoped<IActivitiesDbContext>(s => s.GetRequiredService<TDb>());

        // The activities, and who sees them
        services.AddScoped<IActivityVisibility, ActivityVisibility>();
        services.AddScoped<IActivityListService, ActivityListService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IActivityRemoval, ActivityRemoval>();

        // Who goes, and the mails to them
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<AttendeeMails>();

        // The part of the activities in the download of one's own data
        services.AddScoped<IOwnDataPart, OwnDataPart>();

        return services;
    }

    /// <summary>Finds a server that does not know the time zones. One sentence for each problem.</summary>
    public static IEnumerable<string> CheckTimeZones() => TimeZoneCheck.Find("America/New_York");
}
