using CommonLibraries.AspNetCore.Cors.Settings;
using CommonLibraries.AspNetCore.SecurityHeaders;
using CommonLibraries.Core.Helpers;
using LetsMeet.Common;

namespace LetsMeet;

/// <summary>Finds settings that contradict each other or have the wrong form, before anything uses them.</summary>
internal static class SettingsCheck
{
    /// <summary>The caches that the application allows. A database would be slower than what it caches.</summary>
    private enum CacheChoice
    {
        InMemory,
        Redis
    }

    /// <param name="configuration">The settings.</param>
    /// <param name="environment">The name of the environment, such as <c>Production</c>.</param>
    /// <returns>One sentence for each problem, without secrets.</returns>
    public static IReadOnlyList<string> FindProblems(IConfiguration configuration, string environment) =>
    [
        .. checkHttp(configuration),
        .. Database.Startup.CheckDatabaseSettings(configuration),
        .. checkCache(configuration),
        .. Services.FileStorage.Startup.CheckFileStorageSettings(configuration),
        .. Services.Email.StartupExtensions.CheckEmailSettings(configuration, environment),
        .. Common.Startup.CheckFeatureSettings(configuration, environment),
        .. Services.Activities.StartupExtensions.CheckTimeZones()
    ];

    private static List<string> checkHttp(IConfiguration configuration)
    {
        var problems = new List<string>();
        configuration.ReadSection<SecurityHeadersSettings>("SecurityHeaders", problems);
        var settings = configuration.ReadSection<HttpSettings>("HttpSettings", problems);
        foreach (var url in settings.Urls)
            // "+" and "*" stand for all addresses of the computer, and are no host names.
            if (!Uri.TryCreate(url.Replace("//+", "//any").Replace("//*", "//any"), UriKind.Absolute, out var parsed)
                || parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
                problems.Add($"HttpSettings:Urls has \"{url}\", but an address looks like http://localhost:8080.");
        if (!string.IsNullOrWhiteSpace(settings.PublicUrl) && !isPublicUrl(settings.PublicUrl))
            problems.Add($"HttpSettings:PublicUrl is \"{settings.PublicUrl}\", but it has to be an address such as https://letsmeet.example.com.");
        return problems;
    }

    private static List<string> checkCache(IConfiguration configuration)
    {
        var problems = new List<string>();
        var type = configuration.ReadChoice<CacheChoice>("CacheSettings:Type", problems);
        const string redis = "CacheSettings:RedisCacheSettings:Configuration";
        const string size = "CacheSettings:InMemoryCacheSettings:MaxCacheSize";
        if (type == CacheChoice.Redis)
            problems.Require("CacheSettings:Type is \"Redis\"", (redis, configuration[redis]));
        else if (configuration[size] is { } text && !string.IsNullOrWhiteSpace(text) && !isSize(text))
            problems.Add($"{size} has to be a size with its unit, such as 500kb, 50mb or 1gb.");
        return problems;
    }

    private static bool isPublicUrl(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var url))
            return false;

        // Paths are added to it, so nothing may stand behind its own path.
        var endsWithPath = url.Query.Length == 0 && url.Fragment.Length == 0;
        var isWeb = url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;
        return isWeb && endsWithPath && url.UserInfo.Length == 0;
    }

    private static bool isSize(string text)
    {
        try
        {
            SizeHelper.GetSize(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>The section that CommonLibraries reads.</summary>
    private sealed class HttpSettings
    {
        public string[] Urls { get; set; } = [];

        public string PublicUrl { get; set; } = "";

        public CorsHeaders Cors { get; set; } = new();
    }
}
