using System.Net;
using System.Net.Http.Headers;
using System.Text;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Database;
using LetsMeet.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Api;

/// <summary>Who may call what, for every line of <see cref="EndpointTable"/>.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class EndpointTests
{
    private static readonly AccountInfo ada = new() { Id = Guid.CreateVersion7(), UserName = "ada", DisplayName = "Ada", Disabled = false };

    private readonly TestApp _app = new()
    {
        AddServices = services =>
        {
            TestLogin.Add(services);
            TestAccounts.Add(services);
        }
    };

    // Whoever has no account is signed out, whatever the endpoint.
    [OneTimeSetUp]
    public async Task AddAccount()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        await TestAccounts.CreateTableAsync(db);
        await TestAccounts.AddAsync(db, ada);
    }

    [OneTimeTearDown]
    public ValueTask Stop() => _app.DisposeAsync();

    [TestCaseSource(typeof(EndpointTable), nameof(EndpointTable.All))]
    public async Task Only_who_may_call_it_gets_in(Endpoint endpoint)
    {
        var nobody = await sendAsync(_app.CreateClient(), endpoint);
        if (endpoint.Permission is not { } needed)
        {
            Assert.That(nobody, isIn);
            return;
        }
        Assert.That(nobody, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await signedInWithAsync(needed), isIn, "with the permission itself");
        Assert.That(await signedInWithAsync(Permission.SuperAdmin), isIn, "with all of them");
        if (needed == Permission.Public)
            return;
        // No other permission includes one that is needed here. If that changes, it has to be written down here too: a list that is read
        // from the tree would be wrong together with the tree.
        var others = Enum.GetValues<Permission>().Except([needed, Permission.SuperAdmin]).ToArray();
        Assert.That(await signedInWithAsync(others), Is.EqualTo(HttpStatusCode.Forbidden), "with all others");

        Task<HttpStatusCode> signedInWithAsync(params Permission[] permissions) =>
            sendAsync(signIn(permissions), endpoint);
    }

    [TestCase("GET", "/api/activities?filter=Everything", null)]
    [TestCase("GET", "/api/activities?count=51", null)]
    [TestCase("GET", "/api/activities/{id}/attendees?count=51", null)]
    [TestCase("GET", "/api/activities/{id}/comments?count=101", null)]
    [TestCase("GET", "/api/activities/{id}/comments/changes", null)]
    [TestCase("POST", "/api/activities", """{"title":"Coffee"}""")]
    [TestCase("POST", "/api/activities",
        """{"title":"Coffee","description":"x","category":7,"city":"x","venue":"x","startsAtLocal":"2030-06-18T18:00","timeZone":"Europe/Budapest"}""")]
    [TestCase("POST", "/api/activities",
        """{"title":"Coffee","description":"x","category":"Food","city":"x","venue":"x","startsAtLocal":"2030-06-18 18:00","timeZone":"Europe/Budapest"}""")]
    [TestCase("POST", "/api/moderation/reports/{id}/close", """{"resolution":"None"}""")]
    [TestCase("POST", "/api/moderation/reports/{id}/close", """{"resolution":"AccountDeleted"}""")]
    public async Task What_the_description_does_not_allow_is_refused(string method, string path, string? body) =>
        Assert.That(await sendAsync(signIn(Permission.SuperAdmin), new(method, path, null, "", Body: body)),
            Is.EqualTo(HttpStatusCode.BadRequest));

    [Test]
    public async Task A_photo_without_a_file_is_refused()
    {
        using var form = new MultipartFormDataContent { { new StringContent("0"), "cropX" } };
        var response = await signIn().PostAsync("/api/photos", form);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task An_endpoint_without_code_says_so()
    {
        var response = await signIn(Permission.Moderator).GetAsync("/api/moderation/summary");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("LetsMeet cannot do this yet."));
    }

    private HttpClient signIn(params Permission[] permissions) => TestLogin.SignIn(_app.CreateClient(), ada.Id, permissions);

    private static async Task<HttpStatusCode> sendAsync(HttpClient client, Endpoint endpoint)
    {
        var path = endpoint.Path.Replace("{size}", "thumb").Replace("{id}", EndpointTable.AnyId).Replace("{commentId}", EndpointTable.AnyId);
        using var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), path) { Content = contentOf(endpoint.Body) };
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    // The sample ids exist nowhere, so "not found" is a fine answer. "Invalid input" is not: the sample has to reach the action.
    private static NUnit.Framework.Constraints.Constraint isIn =>
        Is.AnyOf(HttpStatusCode.OK, HttpStatusCode.Created, HttpStatusCode.NoContent, HttpStatusCode.NotFound, HttpStatusCode.NotImplemented);

    private static HttpContent? contentOf(string? body)
    {
        if (body == null)
            return null;
        if (body != EndpointTable.Picture)
            return new StringContent(body, Encoding.UTF8, "application/json");
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { file, "file", "me.png" }, { new StringContent("0"), "cropX" } };
    }
}
