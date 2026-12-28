using CommonLibraries.AspNetCore.HostedJobs;
using LetsMeet.Services.Email.Services.Outbox;
using LetsMeet.Services.Email.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Email.Jobs;

/// <summary>Sends the mails about activities. It runs on every server without asking the others, because they share the mails one by one.</summary>
internal sealed class MailOutboxJob(IOptionsMonitor<MailOutboxSettings> monitor) : IHostedJob<MailOutboxSettings>
{
    public string Name => "MailOutbox";

    public IOptionsMonitor<MailOutboxSettings> GetSettings() => monitor;

    public Task Run(MailOutboxSettings settings, IServiceProvider services, CancellationToken cancelToken) =>
        services.GetRequiredService<IOutboxSender>().SendDueAsync(cancelToken);
}
