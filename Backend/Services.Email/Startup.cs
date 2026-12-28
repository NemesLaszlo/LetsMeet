using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Services.Email.Jobs;
using LetsMeet.Services.Email.Services;
using LetsMeet.Services.Email.Services.Outbox;
using LetsMeet.Services.Email.Services.Texts;
using LetsMeet.Services.Email.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MimeKit;

namespace LetsMeet.Services.Email;

public static class StartupExtensions
{
    private const string Section = "EmailSettings";
    private const string PublicUrl = "HttpSettings:PublicUrl";

    /// <summary>Registers <see cref="IEmailSender"/> with the section <c>EmailSettings</c>, and the mails about activities.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddEmail<TDb>(this IServiceCollection services, IConfiguration configuration) where TDb : IEmailDbContext
    {
        // The tables
        services.AddScoped<IEmailDbContext>(s => s.GetRequiredService<TDb>());

        // Mail over SMTP
        services.AddSingleton(configuration.ReadSection<EmailSettings>(Section, []));
        services.AddSingleton<IEmailSender, EmailSender>();

        // The texts of the mails
        services.AddSingleton(new MailLinks(findPublicUrl(configuration)));
        services.AddSingleton<ActivityMailText>();

        // The mails that wait, and the job that sends them
        services.AddSingleton<MailServerState>();
        services.AddScoped<IOutboxSender, OutboxSender>();
        services.Common().AddHostedJob<MailOutboxJob, MailOutboxSettings>();

        return services;
    }

    /// <summary>What is wrong with the settings, one sentence each.</summary>
    public static IEnumerable<string> CheckEmailSettings(IConfiguration configuration, string environment)
    {
        var problems = new List<string>();
        configuration.ReadChoice<EmailEncryption>($"{Section}:Encryption", problems);
        if (problems.Count > 0)
            return problems;

        var settings = configuration.ReadSection<EmailSettings>(Section, problems);
        if (settings.SmtpHost.Length == 0 || problems.Count > 0)
            return problems;

        if (settings.SmtpPort is < 1 or > 65535)
            problems.Add($"{Section}:SmtpPort is {settings.SmtpPort}, but a port is a number from 1 to 65535.");

        problems.Require($"{Section}:SmtpHost is set", ($"{Section}:FromEmail", settings.FromEmail));
        if (settings.FromEmail.Length > 0 && !isAddress(settings.FromEmail))
            problems.Add($"{Section}:FromEmail is \"{settings.FromEmail}\", which is not an email address.");

        if (!string.Equals(environment, Environments.Development, StringComparison.OrdinalIgnoreCase))
            problems.Require($"{Section}:SmtpHost is set", (PublicUrl, configuration[PublicUrl]));

        if (settings.SmtpUser.Length == 0 && settings.SmtpPassword.Length > 0)
            problems.Add($"{Section}:SmtpPassword is set, but {Section}:SmtpUser is empty.");
        if (settings.SmtpUser.Length > 0 && settings.SmtpPassword.Length == 0)
            problems.Add($"{Section}:SmtpUser is set, but {Section}:SmtpPassword is empty.");

        return problems;
    }

    private static bool isAddress(string text) => MailboxAddress.TryParse(text, out var address) && address.Address == text;

    /// <summary>The address with which the links in the mails begin.</summary>
    private static string findPublicUrl(IConfiguration configuration)
    {
        var publicUrl = configuration[PublicUrl];
        if (!string.IsNullOrWhiteSpace(publicUrl))
            return publicUrl;

        // This is the address on this computer, which only a developer can use. In other environments the check above asks for the setting.
        var ownUrl = configuration["HttpSettings:Urls:0"] ?? "http://localhost:5000";
        return ownUrl.Replace("//+", "//localhost").Replace("//*", "//localhost");
    }
}
