using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Database;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Email.Models;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Activities;

/// <summary>Two servers on one database of any engine, with a mail server in their settings and a clock that both share.</summary>
internal sealed class ActivityHost : IAsyncDisposable
{
    /// <summary>A Wednesday in winter.</summary>
    public static readonly DateTimeOffset Start = new(2027, 1, 13, 9, 0, 0, TimeSpan.Zero);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly TestEngineDatabase _database;
    private readonly TestApp[] _servers;
    private int _next;

    private ActivityHost(TestEngineDatabase database, params (string, string)[] settings)
    {
        _database = database;
        _servers = [.. Enumerable.Range(0, 2).Select(_ => new TestApp([.. database.Settings, .. settings])
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                services.AddScoped<IAccountQuery, EngineAccounts>().AddSingleton<TimeProvider>(Clock);
            }
        })];
    }

    public TestClock Clock { get; } = new(Start);

    /// <param name="type">The engine.</param>
    /// <param name="withMail">Whether the settings name a mail server. Nothing listens there.</param>
    public static async Task<ActivityHost> StartAsync(DbType type, bool withMail = true)
    {
        var database = new TestEngineDatabase(type);
        await database.MigrateAsync();
        await using (var db = database.Open())
            await EngineAccounts.CreateTableAsync(db);
        return new ActivityHost(database, withMail
            ? [("EmailSettings:Host", "127.0.0.1"), ("EmailSettings:Port", "9"), ("EmailSettings:SenderAddress", "no-reply@example.com")]
            : []);
    }

    public AppDb Open() => _database.Open();

    /// <summary>An activity that a test stores itself, with any start.</summary>
    public static Activity Row(Guid hostId, DateTime startsAt)
    {
        var row = TestRows.Activity(hostId);
        row.StartsAt = startsAt;
        return row;
    }

    /// <summary>A browser of a new member, at one of the servers in turn.</summary>
    public async Task<Browser> SignUpAsync(string name = "Ada", params Permission[] permissions)
    {
        var account = new AccountInfo { Id = Guid.CreateVersion7(), UserName = $"{name}{Interlocked.Increment(ref _next)}", DisplayName = name, Disabled = false };
        await using var db = Open();
        await EngineAccounts.AddAsync(db, account);
        return BrowserOf(account.Id, permissions);
    }

    public Task<Browser[]> SignUpAsync(int count) => Task.WhenAll(Enumerable.Range(0, count).Select(i => SignUpAsync($"Member {i:00}")));

    public Browser BrowserOf(Guid accountId, params Permission[] permissions) =>
        new(accountId, TestLogin.SignIn(_servers[Interlocked.Increment(ref _next) % 2].CreateClient(), accountId, permissions));

    /// <summary>What waits to be mailed about an activity: who gets it, and why.</summary>
    public async Task<(Guid To, OutgoingMailKind Kind)[]> MailsAboutAsync(Guid activityId)
    {
        await using var db = Open();
        return [.. (await db.OutgoingMails.Where(m => m.ActivityId == activityId).ToListAsync()).Select(m => (m.ToAccountId, m.Kind))];
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var server in _servers)
            await server.DisposeAsync();
        await _database.DisposeAsync();
    }
}

/// <summary>Somebody who is signed in.</summary>
internal sealed record Browser(Guid Id, HttpClient Client)
{
    public static object Form(string title = "Coffee by the river", string startsAtLocal = "2027-06-18T18:00", string timeZone = "Europe/Budapest",
        string city = "Budapest", string venue = "The café at the bridge ☕", string description = "Bring a book.") =>
        new { title, description, category = "Drinks", city, venue, startsAtLocal, timeZone };

    public async Task<ActivityDTO> CreateAsync(object? form = null)
    {
        var response = await Client.PostAsJsonAsync("/api/activities", form ?? Form());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ActivityDTO>(ActivityHost.Json))!;
    }

    public async Task<T> GetAsync<T>(string path) => (await Client.GetFromJsonAsync<T>(path, ActivityHost.Json))!;

    public Task<ActivityDTO> ReadAsync(Guid id) => GetAsync<ActivityDTO>($"/api/activities/{id}");

    /// <summary>Sends a request. The answer is the status, with the name of the error if there is one: <c>409 ActivityCanceled</c>.</summary>
    public async Task<string> SendAsync(string method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = body == null ? null : JsonContent.Create(body) };
        using var response = await Client.SendAsync(request);
        if (response.IsSuccessStatusCode)
            return $"{(int)response.StatusCode}";
        using var error = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return $"{(int)response.StatusCode} {error.RootElement.GetProperty("error").GetString()}";
    }

    public Task<string> JoinAsync(Guid id) => SendAsync("PUT", $"/api/activities/{id}/attendance");

    public Task<string> LeaveAsync(Guid id) => SendAsync("DELETE", $"/api/activities/{id}/attendance");

    public Task<string> EditAsync(Guid id, object form) => SendAsync("PUT", $"/api/activities/{id}", form);

    public Task<string> CancelAsync(Guid id) => SendAsync("POST", $"/api/activities/{id}/cancel");

    public Task<string> ReactivateAsync(Guid id) => SendAsync("POST", $"/api/activities/{id}/reactivate");

    public Task<string> DeleteAsync(Guid id) => SendAsync("DELETE", $"/api/activities/{id}");
}
