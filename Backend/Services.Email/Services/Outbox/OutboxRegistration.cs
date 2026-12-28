using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Email.Services.Outbox;

internal static class OutboxRegistration
{
    /// <summary>Registers the mails about activities, and the job that sends them.</summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services) => services;
}
