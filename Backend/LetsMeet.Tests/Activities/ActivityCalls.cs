using System.Net;
using System.Net.Http.Json;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Email.Models;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Tables;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Activities;

/// <summary>What the tests of the activities do again and again.</summary>
internal static class ActivityCalls
{
    public static object Form(string title = "Coffee by the river", string startsAtLocal = "2027-06-18T18:00", string timeZone = "Europe/Budapest",
        string city = "Budapest", string venue = "The café at the bridge ☕", string description = "Bring a book.") =>
        new { title, description, category = "Drinks", city, venue, startsAtLocal, timeZone };

    /// <summary>An activity that a test stores itself, with any start.</summary>
    public static Activity Row(Guid hostId, DateTime startsAt)
    {
        var row = TestRows.Activity(hostId);
        row.StartsAt = startsAt;
        return row;
    }

    /// <summary>What waits to be mailed about an activity: who gets it, and why.</summary>
    public static async Task<(Guid To, OutgoingMailKind Kind)[]> MailsAboutAsync(this TwoServers servers, Guid activityId)
    {
        await using var db = servers.Open();
        return [.. (await db.OutgoingMails.Where(m => m.ActivityId == activityId).ToListAsync()).Select(m => (m.ToAccountId, m.Kind))];
    }

    public static async Task<ActivityDTO> CreateAsync(this Browser browser, object? form = null)
    {
        var response = await browser.Client.PostAsJsonAsync("/api/activities", form ?? Form());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ActivityDTO>(TwoServers.Json))!;
    }

    public static Task<ActivityDTO> ReadAsync(this Browser browser, Guid id) => browser.GetAsync<ActivityDTO>($"/api/activities/{id}");

    public static Task<string> JoinAsync(this Browser browser, Guid id) => browser.SendAsync("PUT", $"/api/activities/{id}/attendance");

    public static Task<string> LeaveAsync(this Browser browser, Guid id) => browser.SendAsync("DELETE", $"/api/activities/{id}/attendance");

    public static Task<string> EditAsync(this Browser browser, Guid id, object form) => browser.SendAsync("PUT", $"/api/activities/{id}", form);

    public static Task<string> CancelAsync(this Browser browser, Guid id) => browser.SendAsync("POST", $"/api/activities/{id}/cancel");

    public static Task<string> ReactivateAsync(this Browser browser, Guid id) => browser.SendAsync("POST", $"/api/activities/{id}/reactivate");

    public static Task<string> DeleteAsync(this Browser browser, Guid id) => browser.SendAsync("DELETE", $"/api/activities/{id}");
}
