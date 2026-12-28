using CommonLibraries;
using LetsMeet.Common.Services.Pictures;
using LetsMeet.Services.Members.Filters;
using LetsMeet.Services.Members.Jobs;
using LetsMeet.Services.Members.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members.Services.Photos;

internal static class PhotoRegistration
{
    /// <summary>Registers the photos, the step that every picture goes through, and the job that deletes files nobody needs.</summary>
    public static IServiceCollection AddPhotos(this IServiceCollection services)
    {
        services.Common().AddHostedJob<FileCleanupJob, FileCleanupSettings>();
        return services.AddSingleton<PictureGate>() // one for the server, because it counts
            .AddSingleton<IPictureProcessor, PictureProcessor>().AddScoped<PhotoUploadFilter>()
            .AddScoped<IPhotoService, PhotoService>().AddScoped<IPhotoRemoval, PhotoRemoval>().AddScoped<IFileCleaner, FileCleaner>();
    }
}
