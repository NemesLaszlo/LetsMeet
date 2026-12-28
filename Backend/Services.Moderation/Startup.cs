using LetsMeet.Common.Services.OwnData;
using LetsMeet.Services.Moderation.Services;
using LetsMeet.Services.Moderation.Services.Targets;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Moderation;

public static class Startup
{
    /// <summary>Registers the reports and what moderators do with them. Needs members, activities and comments, which know nothing about reports.</summary>
    /// <remarks>Each <see cref="IReportTarget"/> is one kind of thing that can be reported.</remarks>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddModeration<TDb>(this IServiceCollection services) where TDb : IModerationDbContext =>
        services.AddScoped<IModerationDbContext>(s => s.GetRequiredService<TDb>())
            .AddScoped<IReportService, ReportService>().AddScoped<IModerationService, ModerationService>()
            .AddScoped<IReportTarget, ActivityTarget>().AddScoped<IReportTarget, CommentTarget>()
            .AddScoped<IReportTarget, PhotoTarget>().AddScoped<IReportTarget, MemberTarget>()
            .AddScoped<IOwnDataPart, OwnDataPart>();
}
