using LetsMeet.Common.Settings;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>The servers of <c>Live/compose.yaml</c>, which only run when somebody started them.</summary>
public static class LiveServers
{
    public const int RedisPort = 33379;

    public static (string, string)[] Redis { get; } =
        [("CacheSettings:Type", "Redis"), ("CacheSettings:RedisCacheSettings:Configuration", $"127.0.0.1:{RedisPort}")];

    /// <summary>Leaves the test out unless somebody asked for those that need these servers.</summary>
    public static void Need()
    {
        if (Environment.GetEnvironmentVariable("LETSMEET_LIVE_TESTS") != "1")
            Assert.Ignore("Set LETSMEET_LIVE_TESTS=1 to run the tests that need real servers.");
    }

    public static string ConnectionTo(InternalDbType type, string database) => type switch
    {
        InternalDbType.Postgres => $"Host=127.0.0.1;Port=33432;Username=postgres;Password=LetsMeet_1;Database={database}",
        InternalDbType.MsSql => $"Server=127.0.0.1,33433;User Id=sa;Password=LetsMeet_1;TrustServerCertificate=true;Database={database}",
        InternalDbType.MySql => $"Server=127.0.0.1;Port=33306;User ID=root;Password=LetsMeet_1;Database={database}",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
