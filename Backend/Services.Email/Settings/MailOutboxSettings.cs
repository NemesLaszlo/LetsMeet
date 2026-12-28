using CommonLibraries.AspNetCore.HostedJobs;

namespace LetsMeet.Services.Email.Settings;

/// <summary>When <see cref="Jobs.MailOutboxJob"/> runs: at the start and then every 15 seconds. No section of the settings changes it.</summary>
public sealed class MailOutboxSettings : HostedJobSettings
{
    public MailOutboxSettings()
    {
        Enabled = true;
        IntervalSettings = new() { Interval = TimeSpan.FromSeconds(15) };
    }
}
