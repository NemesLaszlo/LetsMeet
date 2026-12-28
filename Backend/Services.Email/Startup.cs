using LetsMeet.Common;
using LetsMeet.Services.Email.Services;
using LetsMeet.Services.Email.Services.Outbox;
using LetsMeet.Services.Email.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace LetsMeet.Services.Email;

public static class Startup
{
    private const string Section = "EmailSettings";

    /// <summary>Registers <see cref="IEmailSender"/> with the section <c>EmailSettings</c>, and the mails that wait.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddEmail<TDb>(this IServiceCollection services, IConfiguration configuration) where TDb : IEmailDbContext =>
        services.AddSingleton(configuration.ReadSection<EmailSettings>(Section, []))
            .AddSingleton<IEmailSender, EmailSender>()
            .AddScoped<IEmailDbContext>(s => s.GetRequiredService<TDb>())
            .AddOutbox();

    /// <summary>What is wrong with the settings, one sentence each.</summary>
    public static IEnumerable<string> CheckEmailSettings(IConfiguration configuration)
    {
        var problems = new List<string>();
        configuration.ReadChoice<EmailEncryption>($"{Section}:Encryption", problems);
        if (problems.Count > 0)
            return problems;
        var settings = configuration.ReadSection<EmailSettings>(Section, problems);
        if (settings.Host.Length == 0 || problems.Count > 0)
            return problems;
        if (settings.Port is < 1 or > 65535)
            problems.Add($"{Section}:Port is {settings.Port}, but a port is a number from 1 to 65535.");
        problems.Require($"{Section}:Host is set", ($"{Section}:SenderAddress", settings.SenderAddress));
        if (settings.SenderAddress.Length > 0 && !(MailboxAddress.TryParse(settings.SenderAddress, out var sender) && sender.Address == settings.SenderAddress))
            problems.Add($"{Section}:SenderAddress is \"{settings.SenderAddress}\", which is not an email address.");
        if (settings.User.Length == 0 && settings.Password.Length > 0)
            problems.Add($"{Section}:Password is set, but {Section}:User is empty.");
        if (settings.User.Length > 0 && settings.Password.Length == 0)
            problems.Add($"{Section}:User is set, but {Section}:Password is empty.");
        return problems;
    }
}
