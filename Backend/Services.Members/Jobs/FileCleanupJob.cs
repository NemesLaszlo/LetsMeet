using CommonLibraries.AspNetCore.HostedJobs;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Services.Members.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Members.Jobs;

/// <summary>
/// Deletes the folders that a request could not delete, because the store did not answer or the server ended. It runs on every server
/// without asking the others: deleting twice does no harm.
/// </summary>
internal sealed class FileCleanupJob(IOptionsMonitor<FileCleanupSettings> monitor) : IHostedJob<FileCleanupSettings>
{
    public string Name => "FileCleanup";

    public IOptionsMonitor<FileCleanupSettings> GetSettings() => monitor;

    public Task Run(FileCleanupSettings settings, IServiceProvider services, CancellationToken cancelToken) =>
        services.GetRequiredService<IFileCleaner>().DeleteAllAsync(cancelToken);
}
