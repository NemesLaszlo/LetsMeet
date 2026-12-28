using System.Net;
using System.Net.Http.Json;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Comments.Models.DTOs;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Tables;

namespace LetsMeet.Tests.Comments;

/// <summary>What the tests of the comments do again and again.</summary>
internal static class CommentCalls
{
    /// <summary>Stores an activity that starts in a week, of a new host or of the one that is given.</summary>
    public static async Task<Guid> AddActivityAsync(this TwoServers servers, Guid? hostId = null, Guid? id = null, Action<Activity>? change = null)
    {
        var activity = TestRows.Activity(hostId ?? (await servers.SignUpAsync("Host")).Id, id);
        activity.StartsAt = TwoServers.Start.UtcDateTime.AddDays(7);
        change?.Invoke(activity);
        await using var db = servers.Open();
        db.Add(activity);
        await db.SaveChangesAsync();
        return activity.Id;
    }

    public static Task<string> WriteAsync(this Browser browser, Guid activityId, string body, Guid? id = null) =>
        browser.SendAsync("POST", $"/api/activities/{activityId}/comments", new { id = id ?? Guid.NewGuid(), body });

    public static async Task<(HttpStatusCode Status, CommentDTO Comment)> StoreAsync(this Browser browser, Guid activityId, string body, Guid? id = null)
    {
        using var response = await browser.Client.PostAsJsonAsync($"/api/activities/{activityId}/comments", new { id = id ?? Guid.NewGuid(), body });
        Assert.That(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<CommentDTO>(TwoServers.Json))!);
    }

    public static Task<string> RemoveAsync(this Browser browser, Guid activityId, Guid commentId) =>
        browser.SendAsync("DELETE", $"/api/activities/{activityId}/comments/{commentId}");

    public static Task<CommentListDTO> ListAsync(this Browser browser, Guid activityId, string query = "") =>
        browser.GetAsync<CommentListDTO>($"/api/activities/{activityId}/comments{query}");

    public static Task<CommentChangesDTO> ChangesAsync(this Browser browser, Guid activityId, long after) =>
        browser.GetAsync<CommentChangesDTO>($"/api/activities/{activityId}/comments/changes?after={after}");
}
