using System.Text.Json;
using System.Text.Json.Serialization;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Settings;
using LetsMeet.Database;
using LetsMeet.Services.Email.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>Two servers on one database of any engine, with a mail server in their settings and a clock that both share.</summary>
internal sealed class TwoServers : IAsyncDisposable
{
    /// <summary>A Wednesday in winter.</summary>
    public static readonly DateTimeOffset Start = new(2027, 1, 13, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Where the links in the mails lead.</summary>
    public const string PublicUrl = "https://meet.example.com";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly TestEngineDatabase _database;
    private readonly TestApp[] _servers;
    private int _next;

    private TwoServers(TestEngineDatabase database, Action<IServiceCollection>? addServices, (string, string)[] settings)
    {
        _database = database;
        _servers = [.. Enumerable.Range(0, 2).Select(_ => new TestApp([.. database.Settings, .. settings])
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                TestAccounts.Add(services);
                services.AddSingleton<TimeProvider>(Clock);
                // A test says when mails are sent. Until then it can look at what waits.
                services.Configure<MailOutboxSettings>(job => job.Enabled = false);
                addServices?.Invoke(services);
            }
        })];
    }

    public TestClock Clock { get; } = new(Start);

    /// <param name="type">The engine.</param>
    /// <param name="withMail">Whether the settings name a mail server. Nothing listens there.</param>
    /// <param name="addServices">Stand-ins for services of the application.</param>
    /// <param name="settings">More settings.</param>
    public static async Task<TwoServers> StartAsync(InternalDbType type, bool withMail = true, Action<IServiceCollection>? addServices = null,
        params (string, string)[] settings)
    {
        var database = new TestEngineDatabase(type);
        await database.MigrateAsync();
        await using (var db = database.Open())
            await TestAccounts.CreateTableAsync(db);
        return new TwoServers(database, addServices, withMail
            ? [("EmailSettings:SmtpHost", "127.0.0.1"), ("EmailSettings:SmtpPort", "9"), ("EmailSettings:FromEmail", "no-reply@example.com"),
                ("HttpSettings:PublicUrl", PublicUrl), .. settings]
            : settings);
    }

    public AppDb Open() => _database.Open();

    /// <param name="server">0 or 1.</param>
    public IServiceProvider ServicesOf(int server) => _servers[server].Services;

    /// <summary>A browser of a new member, at one of the servers in turn.</summary>
    public async Task<Browser> SignUpAsync(string name = "Ada", params Permission[] permissions)
    {
        var number = Interlocked.Increment(ref _next);
        var account = new AccountInfo { Id = Guid.CreateVersion7(), UserName = $"{name}{number}", DisplayName = name, Disabled = false };
        await using var db = Open();
        await TestAccounts.AddAsync(db, account);
        return BrowserOf(account.Id, permissions);
    }

    public Task<Browser[]> SignUpAsync(int count) => Task.WhenAll(Enumerable.Range(0, count).Select(i => SignUpAsync($"Member {i:00}")));

    public Browser BrowserOf(Guid accountId, params Permission[] permissions) =>
        BrowserAt(Interlocked.Increment(ref _next) % 2, accountId, permissions);

    /// <param name="server">0 or 1.</param>
    /// <param name="accountId">The account.</param>
    /// <param name="permissions">What it was given.</param>
    public Browser BrowserAt(int server, Guid accountId, params Permission[] permissions) =>
        new(accountId, TestLogin.SignIn(_servers[server].CreateClient(), accountId, permissions), _servers[server]);

    public async ValueTask DisposeAsync()
    {
        foreach (var server in _servers)
            await server.DisposeAsync();
        await _database.DisposeAsync();
    }
}
