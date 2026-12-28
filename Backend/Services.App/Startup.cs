using LetsMeet.Common.Settings;
using LetsMeet.Services.App.Services.App;
using LetsMeet.Services.App.Services.AppInit;
using LetsMeet.Services.App.Services.Health;
using LetsMeet.Services.App.Services.Jobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LetsMeet.Services.App;

public static class StartupExtensions
{
    /// <summary>
    /// Registers what the application knows about itself, what it does at its start, the claims of scheduled jobs and the health checks.
    /// </summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddAppService<TDb>(this IServiceCollection services, DateTime started, InternalDbType databaseType,
        string databaseServer, string databaseName, IWebHostEnvironment env) where TDb : IJobRunDbContext
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IJobRunDbContext>(s => s.GetRequiredService<TDb>());

        // the application itself, and its start
        services.AddSingleton<IAppService>(new AppService(started, databaseType, databaseServer, databaseName, env.ContentRootPath));
        services.AddSingleton<IAppInitService, AppInitService>();

        // scheduled jobs that only one node may do
        services.AddSingleton<IJobRunService, JobRunService>();

        // health checks
        services.AddSingleton<Readiness>();
        services.AddHealthChecks()
            .AddReadyCheck<DatabaseHealthCheck>("database")
            .AddOptionalReadyCheck<CacheHealthCheck>("cache");
        return services;
    }
}
