using System.Net;
using System.Net.Http.Json;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Services.Members.Models.Photos.DTOs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Photos;

/// <summary>What the tests of the photos do again and again.</summary>
internal static class PhotoCalls
{
    private static readonly byte[] picture = TestPictures.Draw(300, 300);

    /// <summary>Two servers that keep their files in one folder.</summary>
    public static Task<TwoServers> StartAsync(InternalDbType type, TempFolder files, Action<IServiceCollection>? addServices = null, params (string, string)[] settings) =>
        TwoServers.StartAsync(type, addServices: addServices, settings: [("FileStorage:Physical:RootPath", files.Path), .. settings]);

    public static MultipartFormDataContent Form(byte[]? file = null, params (string Name, int Value)[] numbers)
    {
        // The name and the type are what the browser says, and nobody believes them.
        var form = new MultipartFormDataContent { { new ByteArrayContent(file ?? picture) { Headers = { ContentType = new("image/jpeg") } }, "file", "me.jpg" } };
        foreach (var (name, value) in numbers)
            form.Add(new StringContent($"{value}"), name);
        return form;
    }

    /// <summary>Sends a photo and gives the status, with the name of the error if there is one.</summary>
    public static async Task<string> UploadAsync(this Browser browser, byte[]? file = null, params (string Name, int Value)[] numbers) =>
        await browser.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/photos") { Content = Form(file, numbers) });

    public static async Task<PhotoDTO> AddPhotoAsync(this Browser browser, byte[]? file = null, params (string Name, int Value)[] numbers)
    {
        using var response = await browser.Client.PostAsync("/api/photos", Form(file, numbers));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<PhotoDTO>(TwoServers.Json))!;
    }

    public static Task<string> SetMainAsync(this Browser browser, Guid id) => browser.SendAsync("PUT", $"/api/photos/{id}/main");

    public static Task<string> DeletePhotoAsync(this Browser browser, Guid id) => browser.SendAsync("DELETE", $"/api/photos/{id}");

    /// <summary>The photos on the page of a member, and which one is the main one.</summary>
    public static async Task<(Guid Id, bool IsMain)[]> PhotosAsync(this Browser browser) =>
        [.. (await browser.GetAsync<OwnMemberDTO>("/api/members/me")).Photos.Select(p => (p.Id, p.IsMain))];

    /// <summary>The files of a member in the store, as <c>photo id/name</c>.</summary>
    public static string[] FilesOf(this TempFolder files, Guid memberId)
    {
        var folder = files.PathOf($"photos/{memberId}");
        return Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Order()]
            : [];
    }
}
