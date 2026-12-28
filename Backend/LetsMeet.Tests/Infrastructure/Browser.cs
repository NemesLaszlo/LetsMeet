using System.Net.Http.Json;
using System.Text.Json;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>Somebody who is signed in.</summary>
internal sealed record Browser(Guid Id, HttpClient Client, TestApp Server)
{
    public async Task<T> GetAsync<T>(string path) => (await Client.GetFromJsonAsync<T>(path, TwoServers.Json))!;

    /// <summary>Sends a request. The answer is the status, with the name of the error if there is one: <c>409 ActivityCanceled</c>.</summary>
    public async Task<string> SendAsync(string method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = body == null ? null : JsonContent.Create(body) };
        return await SendAsync(request);
    }

    /// <inheritdoc cref="SendAsync(string, string, object?)"/>
    public async Task<string> SendAsync(HttpRequestMessage request)
    {
        using var response = await Client.SendAsync(request);
        if (response.IsSuccessStatusCode)
            return $"{(int)response.StatusCode}";
        using var error = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return $"{(int)response.StatusCode} {error.RootElement.GetProperty("error").GetString()}";
    }
}
