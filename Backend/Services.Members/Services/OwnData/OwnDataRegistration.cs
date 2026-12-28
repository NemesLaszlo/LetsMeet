using LetsMeet.Common.Services.OwnData;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members.Services.OwnData;

internal static class OwnDataRegistration
{
    /// <summary>Registers the download of one's own data, and the part of the members in it. The other features register theirs.</summary>
    public static IServiceCollection AddOwnData(this IServiceCollection services) => services.AddScoped<IOwnDataPart, OwnDataPart>();
}
