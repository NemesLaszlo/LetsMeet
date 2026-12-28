using LetsMeet.Common.Authorization;

namespace LetsMeet.Tests.Api;

/// <summary>One endpoint: who may call it, what it answers, and which errors it has beyond those of every endpoint.</summary>
/// <param name="Method">Such as <c>GET</c>.</param>
/// <param name="Path">Such as <c>/api/activities/{id}</c>.</param>
/// <param name="Permission">Null: everybody, also without a login.</param>
/// <param name="Answer">Each status with the name of its content.</param>
/// <param name="Errors">The names of the error codes.</param>
/// <param name="Body">A sample that is valid.</param>
public record Endpoint(string Method, string Path, Permission? Permission, string Answer, string Errors = "", string? Body = null)
{
    public override string ToString() => $"{Method} {Path}";
}

/// <summary>The API as it is meant to be. A new endpoint needs a line here, so nobody forgets to think about who may call it.</summary>
public static class EndpointTable
{
    public const string AnyId = "0193f000-0000-7000-8000-000000000001";

    /// <summary>Stands for a form with a file.</summary>
    public const string Picture = "a picture";

    private const string Activity = """
        {"title":"Coffee","description":"By the river.","category":"Drinks","city":"Budapest","venue":"Cafe","startsAtLocal":"2030-06-18T18:00","timeZone":"Europe/Budapest"}
        """;

    public static IReadOnlyList<Endpoint> All { get; } =
    [
        new("GET", "/api/app", null, "200 AppInfoDTO"),
        new("GET", "/api/app/time-zones", Permission.Public, "200 string[]"),

        new("GET", "/api/activities", Permission.Public, "200 ActivityListDTO"),
        new("GET", "/api/activities/{id}", Permission.Public, "200 ActivityDTO", "ActivityNotFound"),
        new("GET", "/api/activities/{id}/attendees", Permission.Public, "200 PaginationDTOOfAttendeeDTO", "ActivityNotFound"),
        new("POST", "/api/activities", Permission.Public, "201 ActivityDTO", "InvalidTimeZone, InvalidLocalTime, StartInPast, TooManyActivities", Activity),
        new("PUT", "/api/activities/{id}", Permission.Public, "200 ActivityDTO",
            "InvalidTimeZone, InvalidLocalTime, StartInPast, NotHost, ActivityNotFound, ActivityCanceled, ActivityStarted", Activity),
        new("POST", "/api/activities/{id}/cancel", Permission.Public, "200 ActivityDTO", "NotHost, ActivityNotFound, ActivityStarted"),
        new("POST", "/api/activities/{id}/reactivate", Permission.Public, "200 ActivityDTO", "NotHost, ActivityNotFound, ActivityStarted"),
        new("DELETE", "/api/activities/{id}", Permission.Public, "204", "NotHost, ActivityNotFound"),
        new("PUT", "/api/activities/{id}/attendance", Permission.Public, "204", "ActivityNotFound, ActivityCanceled, ActivityStarted"),
        new("DELETE", "/api/activities/{id}/attendance", Permission.Public, "204", "ActivityNotFound, HostCannotLeave, ActivityStarted"),

        new("GET", "/api/activities/{id}/comments", Permission.Public, "200 CommentListDTO", "ActivityNotFound"),
        new("GET", "/api/activities/{id}/comments/changes?after=0", Permission.Public, "200 CommentChangesDTO", "ActivityNotFound"),
        new("POST", "/api/activities/{id}/comments", Permission.Public, "200 CommentDTO, 201 CommentDTO",
            "ActivityNotFound, CommentIdTaken, TooManyComments", $$"""{"id":"{{AnyId}}","body":"See you there"}"""),
        new("DELETE", "/api/activities/{id}/comments/{commentId}", Permission.Public, "204", "Forbidden, ActivityNotFound, CommentNotFound"),

        new("GET", "/api/members/{id}", Permission.Public, "200 MemberDTO", "MemberNotFound"),
        new("GET", "/api/members/me", Permission.Public, "200 OwnMemberDTO"),
        new("PUT", "/api/members/me", Permission.Public, "200 OwnMemberDTO", Body: """{"bio":"","notifyByEmail":true}"""),
        new("GET", "/api/members/me/export", Permission.Public, "200 application/zip"),
        new("GET", "/api/members/{id}/activities", Permission.Public, "200 ActivityListDTO", "MemberNotFound"),
        new("GET", "/api/members/{id}/followers", Permission.Public, "200 PaginationDTOOfFollowedMemberDTO", "MemberNotFound"),
        new("GET", "/api/members/{id}/following", Permission.Public, "200 PaginationDTOOfFollowedMemberDTO", "MemberNotFound"),
        new("PUT", "/api/members/{id}/follow", Permission.Public, "204", "CannotFollowSelf, MemberNotFound"),
        new("DELETE", "/api/members/{id}/follow", Permission.Public, "204", "CannotFollowSelf, MemberNotFound"),

        new("POST", "/api/photos", Permission.Public, "201 PhotoDTO",
            "PhotoTooLarge, TooManyPhotos, PhotoNotAPicture, PhotoTooManyPixels, PhotoCropInvalid, ServerBusy, FileStoreUnavailable", Picture),
        new("PUT", "/api/photos/{id}/main", Permission.Public, "204", "PhotoNotFound"),
        new("DELETE", "/api/photos/{id}", Permission.Public, "204", "PhotoNotFound"),
        new("GET", "/api/photos/{id}/{size}", Permission.Public, "200 image/webp", "PhotoNotFound, FileStoreUnavailable"),

        new("POST", "/api/reports", Permission.Public, "200 ReportIdDTO, 201 ReportIdDTO", "CannotReportOwn, ReportTargetNotFound, TooManyReports",
            $$"""{"kind":"Comment","targetId":"{{AnyId}}","reason":"Spam"}"""),
        new("GET", "/api/moderation/summary", Permission.Moderator, "200 ModerationSummaryDTO"),
        new("GET", "/api/moderation/reports", Permission.Moderator, "200 PaginationDTOOfReportSummaryDTO"),
        new("GET", "/api/moderation/reports/{id}", Permission.Moderator, "200 ReportDTO", "ReportNotFound"),
        new("POST", "/api/moderation/reports/{id}/close", Permission.Moderator, "204", "ReportNotFound, CannotJudgeSelf, ReportAlreadyClosed", """{"resolution":"Dismissed"}"""),
        new("DELETE", "/api/moderation/members/{id}/bio", Permission.Moderator, "204", "MemberNotFound")
    ];
}
