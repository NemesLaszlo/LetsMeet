using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members.Services.Follows;

internal static class FollowRegistration
{
    /// <summary>Registers following and the lists of followers.</summary>
    public static IServiceCollection AddFollows(this IServiceCollection services) =>
        services.AddScoped<IFollowService, FollowService>();
}
