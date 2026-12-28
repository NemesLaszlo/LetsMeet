using System.Net;
using System.Net.Http.Json;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Comments;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Photos;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Moderation;

/// <summary>What the tests of the reports do again and again.</summary>
internal static class ModerationCalls
{
    public static readonly ReportKind[] AllKinds = Enum.GetValues<ReportKind>();

    public static Task<Browser> SignUpModeratorAsync(this TwoServers servers) => servers.SignUpAsync("Moderator", Permission.Moderator);

    /// <summary>Makes something of the member that can be reported, and gives its id.</summary>
    public static async Task<Guid> MakeAsync(this Browser owner, ReportKind kind) => kind switch
    {
        ReportKind.Activity => (await owner.CreateAsync()).Id,
        ReportKind.Comment => (await owner.StoreAsync((await owner.CreateAsync()).Id, "Nobody wants to read this")).Comment.Id,
        ReportKind.Photo => (await owner.AddPhotoAsync()).Id,
        ReportKind.Member => owner.Id,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The tests cannot make this yet.")
    };

    public static Task<string> TryReportAsync(this Browser browser, ReportKind kind, Guid targetId, string? text = null) =>
        browser.SendAsync("POST", "/api/reports", new { kind = $"{kind}", targetId, reason = "Harassment", text });

    public static async Task<(HttpStatusCode Status, Guid Id)> ReportAsync(this Browser browser, ReportKind kind, Guid targetId, string? text = null)
    {
        using var response = await browser.Client.PostAsJsonAsync("/api/reports", new { kind = $"{kind}", targetId, reason = "Harassment", text });
        Assert.That(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<ReportIdDTO>(TwoServers.Json))!.Id);
    }

    public static Task<ReportDTO> ReadReportAsync(this Browser moderator, Guid id) => moderator.GetAsync<ReportDTO>($"/api/moderation/reports/{id}");

    public static Task<string> CloseAsync(this Browser moderator, Guid reportId, ReportResolution resolution) =>
        moderator.SendAsync("POST", $"/api/moderation/reports/{reportId}/close", new { resolution = $"{resolution}" });

    /// <summary>The reports about a thing as they are stored.</summary>
    public static async Task<Report[]> ReportsAboutAsync(this TwoServers servers, Guid targetId)
    {
        await using var db = servers.Open();
        return await db.Reports.AsNoTracking().Where(r => r.TargetId == targetId).ToArrayAsync();
    }
}
