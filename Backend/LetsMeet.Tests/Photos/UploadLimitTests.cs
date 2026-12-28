using System.Net;
using LetsMeet.Tests.Infrastructure;

namespace LetsMeet.Tests.Photos;

/// <summary>The size of an upload at a real server, which has limits of its own.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class UploadLimitTests
{
    [Test]
    public async Task A_file_without_a_length_is_stopped_at_the_limit()
    {
        using var client = start("1mb", out var app);
        await using var _ = app;
        // Hardly more than the limit, because the server closes the connection when it has seen enough.
        using var response = await sendAsync(client, new byte[1_200_000], isChunked: true);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"error\":\"PhotoTooLarge\""));
    }

    [Test]
    public async Task A_file_that_is_too_large_gets_an_answer_and_no_broken_connection()
    {
        using var client = start("1mb", out var app);
        await using var _ = app;
        for (var i = 0; i < 5; i++)
        {
            using var response = await sendAsync(client, new byte[8_000_000], isChunked: false);
            Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"error\":\"PhotoTooLarge\""));
        }
    }

    [Test]
    public async Task The_setting_may_allow_more_than_the_server_does_by_default()
    {
        using var client = start("40mb", out var app);
        await using var _ = app;
        // The server alone takes 30 million bytes.
        using var response = await sendAsync(client, new byte[35_000_000], isChunked: false);
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"error\":\"PhotoNotAPicture\""));
    }

    private static HttpClient start(string limit, out TestApp app)
    {
        app = new TestApp(("HttpSettings:Urls:0", "http://127.0.0.1:0"), ("PhotoSettings:MaxUploadSize", limit)) { AddServices = TestLogin.Add };
        app.UseKestrel();
        return TestLogin.SignIn(app.CreateClient(), Guid.NewGuid());
    }

    private static Task<HttpResponseMessage> sendAsync(HttpClient client, byte[] file, bool isChunked) => client.SendAsync(
        new HttpRequestMessage(HttpMethod.Post, "/api/photos") { Content = PhotoCalls.Form(file), Headers = { TransferEncodingChunked = isChunked } });
}
