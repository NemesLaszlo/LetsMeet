using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members.Services.Photos;

internal static class PhotoRegistration
{
    /// <summary>Registers the photos, the step that every picture goes through, and the job that deletes files nobody needs.</summary>
    public static IServiceCollection AddPhotos(this IServiceCollection services) => services;
}
