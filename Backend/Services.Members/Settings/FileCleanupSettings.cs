using CommonLibraries.AspNetCore.HostedJobs;

namespace LetsMeet.Services.Members.Settings;

/// <summary>When <see cref="Jobs.FileCleanupJob"/> runs: at the start and then every hour. No section of the settings changes it.</summary>
public sealed class FileCleanupSettings : HostedJobSettings
{
    public FileCleanupSettings()
    {
        Enabled = true;
        IntervalSettings = new() { Interval = TimeSpan.FromHours(1) };
    }
}
