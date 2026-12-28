using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Common;

public static class StartupExtensions
{
    /// <summary>
    /// Registers the sections <c>ActivitySettings</c>, <c>CommentSettings</c>, <c>PhotoSettings</c> and <c>DemoData</c>. They are here
    /// because more than one project reads them, through <c>IOptionsMonitor</c>.
    /// </summary>
    public static IServiceCollection AddFeatureSettings(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ActivitySettings>(configuration.GetSection(ActivitySettings.Section))
            .Configure<CommentSettings>(configuration.GetSection(CommentSettings.Section))
            .Configure<PhotoSettings>(configuration.GetSection(PhotoSettings.Section))
            .Configure<DemoDataSettings>(configuration.GetSection(DemoDataSettings.Section));

    /// <summary>What is wrong with the settings, one sentence each.</summary>
    /// <param name="configuration">The settings.</param>
    /// <param name="environment">The name of the environment, such as <c>Production</c>.</param>
    public static IEnumerable<string> CheckFeatureSettings(IConfiguration configuration, string environment)
    {
        var problems = new List<string>();
        check<ActivitySettings>(ActivitySettings.Section);
        check<CommentSettings>(CommentSettings.Section);
        check<PhotoSettings>(PhotoSettings.Section);
        if (check<DemoDataSettings>(DemoDataSettings.Section).Enabled && environment is not ("Development" or "Demo"))
            problems.Add($"{DemoDataSettings.Section}:{nameof(DemoDataSettings.Enabled)} is true, but the environment is \"{environment}\". The password "
                + "of the demo members is public, so they are made only in the environments Development and Demo.");
        return problems;

        T check<T>(string section) where T : class, new()
        {
            var settings = configuration.ReadSection<T>(section, problems);
            var broken = new List<ValidationResult>();
            Validator.TryValidateObject(settings, new ValidationContext(settings), broken, validateAllProperties: true);
            problems.AddRange(broken.Select(b => b.ErrorMessage!));
            return settings;
        }
    }
}
