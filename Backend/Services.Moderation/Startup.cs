using LetsMeet.Common.Services.OwnData;
using LetsMeet.Services.Moderation.Services;
using LetsMeet.Services.Moderation.Services.Targets;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Moderation;

public static class StartupExtensions
{
    /// <summary>Registers the reports and what moderators do with them. Needs members, activities and comments, which know nothing about reports.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddModeration<TDb>(this IServiceCollection services) where TDb : IModerationDbContext
    {
        // The tables
        services.AddScoped<IModerationDbContext>(s => s.GetRequiredService<TDb>());

        // Sending reports, and deciding about them
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IModerationService, ModerationService>();

        // Each kind of thing that can be reported
        services.AddScoped<IReportTarget, ActivityTarget>();
        services.AddScoped<IReportTarget, CommentTarget>();
        services.AddScoped<IReportTarget, PhotoTarget>();
        services.AddScoped<IReportTarget, MemberTarget>();

        // The part of the reports in the download of one's own data
        services.AddScoped<IOwnDataPart, OwnDataPart>();

        return services;
    }
}
