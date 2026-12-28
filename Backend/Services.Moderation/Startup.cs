using LetsMeet.Common.Services.OwnData;
using LetsMeet.Services.Moderation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Moderation;

public static class Startup
{
    /// <summary>Registers the reports and what moderators do with them. Needs members, activities and comments, which know nothing about reports.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddModeration<TDb>(this IServiceCollection services) where TDb : IModerationDbContext =>
        services.AddScoped<IModerationDbContext>(s => s.GetRequiredService<TDb>())
            .AddScoped<IOwnDataPart, OwnDataPart>();
}
