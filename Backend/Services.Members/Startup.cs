using CommonLibraries;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Services.OwnData;
using LetsMeet.Common.Services.Pictures;
using LetsMeet.Services.Members.Filters;
using LetsMeet.Services.Members.Jobs;
using LetsMeet.Services.Members.Services.Follows;
using LetsMeet.Services.Members.Services.Members;
using LetsMeet.Services.Members.Services.OwnData;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Services.Members.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members;

public static class StartupExtensions
{
    /// <summary>Registers the pages of the members, who sees whom, followers, photos, and the download of one's own data.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddMembers<TDb>(this IServiceCollection services) where TDb : IMembersDbContext
    {
        // The tables
        services.AddScoped<IMembersDbContext>(s => s.GetRequiredService<TDb>());

        // The pages of the members, and the rules for who sees whom and who gets mails
        services.AddScoped<IMemberVisibility, MemberVisibility>();
        services.AddScoped<IMailAddressQuery, MailAddressQuery>();
        services.AddScoped<IMemberService, MemberService>();

        // Followers
        services.AddScoped<IFollowService, FollowService>();

        // The step that every picture goes through. The gate counts the open pictures of the server, so there is one for all requests
        services.AddSingleton<PictureGate>();
        services.AddSingleton<IPictureProcessor, PictureProcessor>();

        // Photos
        services.AddScoped<PhotoUploadFilter>();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<IPhotoRemoval, PhotoRemoval>();

        // Files that nobody needs any more, and the job that deletes what a request could not
        services.AddScoped<IFileCleaner, FileCleaner>();
        services.Common().AddHostedJob<FileCleanupJob, FileCleanupSettings>();

        // The part of the members in the download of one's own data. The other features register theirs
        services.AddScoped<IOwnDataPart, OwnDataPart>();

        return services;
    }
}
