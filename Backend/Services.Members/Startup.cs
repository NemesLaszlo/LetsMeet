using LetsMeet.Services.Members.Services.Follows;
using LetsMeet.Services.Members.Services.Members;
using LetsMeet.Services.Members.Services.OwnData;
using LetsMeet.Services.Members.Services.Photos;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members;

public static class Startup
{
    /// <summary>Registers the pages of the members, who sees whom, followers, photos, and the download of one's own data.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddMembers<TDb>(this IServiceCollection services) where TDb : IMembersDbContext =>
        services.AddScoped<IMembersDbContext>(s => s.GetRequiredService<TDb>())
            .AddMemberPages()
            .AddFollows()
            .AddPhotos()
            .AddOwnData();
}
