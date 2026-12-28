using LetsMeet.Common.Services.OwnData;
using LetsMeet.Services.Activities.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Activities;

public static class Startup
{
    /// <summary>Registers the activities, attending them, and the time zones. Needs the members.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddActivities<TDb>(this IServiceCollection services) where TDb : IActivitiesDbContext =>
        services.AddScoped<IActivitiesDbContext>(s => s.GetRequiredService<TDb>())
            .AddScoped<IOwnDataPart, OwnDataPart>();

    /// <summary>Finds a server that does not know the time zones. One sentence for each problem.</summary>
    public static IEnumerable<string> CheckTimeZones() => TimeZoneCheck.Find("America/New_York");
}
