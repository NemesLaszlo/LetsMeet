using CommonLibraries;
using LetsMeet.Common.Settings;
using Microsoft.AspNetCore.Http;

namespace LetsMeet.Common;

/// <summary>
/// Creates the errors of the API: <c>throw Errors.ActivityNotFound()</c>. A message is always the same text. What a person typed goes into
/// the details, because messages are kept for administrators and details are not.
/// </summary>
public static class Errors
{
    /// <param name="details">What happened, only when <c>UseDetailedExceptions</c> allows it.</param>
    public static AppException Unexpected(object? details = null) =>
        new AppException<ErrorCode>(ErrorCode.Unexpected, details, "Something went wrong.", StatusCodes.Status500InternalServerError);

    /// <summary>For an endpoint that is described but does nothing yet.</summary>
    public static AppException NotBuiltYet() =>
        new AppException<ErrorCode>(ErrorCode.Unexpected, "LetsMeet cannot do this yet.", StatusCodes.Status501NotImplemented);

    /// <param name="message">What is wrong with the input.</param>
    /// <param name="details">The fields and their messages, if there are any.</param>
    /// <param name="status">A more exact status, if there is one.</param>
    public static AppException InvalidInput(string message, object? details = null, int status = StatusCodes.Status400BadRequest) =>
        new AppException<ErrorCode>(ErrorCode.InvalidInput, details, message, status);

    public static AppException LoginRequired() =>
        new AppException<ErrorCode>(ErrorCode.LoginRequired, "Log in first.", StatusCodes.Status401Unauthorized);

    public static AppException Forbidden() => forbidden(ErrorCode.Forbidden, "This is not allowed.");

    public static AppException NotFound(string message) => notFound(ErrorCode.NotFound, message);

    /// <summary>What <c>IFileStore</c> throws while the store does not answer.</summary>
    public static AppException FileStoreUnavailable() => unavailable(ErrorCode.FileStoreUnavailable, "The files cannot be reached.");

    // Activities

    /// <summary>Also when the host is not visible.</summary>
    public static AppException ActivityNotFound() => notFound(ErrorCode.ActivityNotFound, "There is no such activity.");

    public static AppException NotHost() => forbidden(ErrorCode.NotHost, "Only the host can do this.");

    /// <summary>The name of the time zone is not in the IANA list of the server.</summary>
    public static AppException InvalidTimeZone() => badRequest(ErrorCode.InvalidTimeZone, "There is no such time zone.");

    /// <summary>The clocks of the time zone skip this time, because they go forward for the summer.</summary>
    public static AppException InvalidLocalTime() => badRequest(ErrorCode.InvalidLocalTime, "This time does not exist in the time zone.");

    public static AppException StartInPast() => badRequest(ErrorCode.StartInPast, "The start is in the past.");

    /// <summary>The member created <see cref="ActivitySettings.MaxPerDay"/> activities in the last 24 hours.</summary>
    /// <param name="retryAfter">The time until the oldest of them does not count any more.</param>
    public static AppException TooManyActivities(TimeSpan retryAfter) =>
        new LimitReachedException(ErrorCode.TooManyActivities, "Too many activities in a day.", retryAfter);

    public static AppException ActivityCanceled() => conflict(ErrorCode.ActivityCanceled, "The activity is canceled.");

    /// <summary>After the start only comments and deleting change anything.</summary>
    public static AppException ActivityStarted() => conflict(ErrorCode.ActivityStarted, "The activity has started.");

    public static AppException HostCannotLeave() => conflict(ErrorCode.HostCannotLeave, "The host cannot leave the activity.");

    // Comments

    public static AppException CommentNotFound() => notFound(ErrorCode.CommentNotFound, "There is no such comment.");

    /// <summary>The id belongs to a comment of somebody else or of another activity.</summary>
    public static AppException CommentIdTaken() => conflict(ErrorCode.CommentIdTaken, "Another comment has this id.");

    /// <summary>The member wrote <see cref="CommentSettings.MaxPerMinute"/> comments in the last minute.</summary>
    /// <param name="retryAfter">The time until the oldest of them does not count any more.</param>
    public static AppException TooManyComments(TimeSpan retryAfter) =>
        new LimitReachedException(ErrorCode.TooManyComments, "Too many comments in a minute.", retryAfter);

    // Members and their photos

    /// <summary>Also for a disabled account.</summary>
    public static AppException MemberNotFound() => notFound(ErrorCode.MemberNotFound, "There is no such member.");

    public static AppException CannotFollowSelf() => badRequest(ErrorCode.CannotFollowSelf, "Nobody can follow themselves.");

    /// <summary>Also for a photo of somebody who is not visible.</summary>
    public static AppException PhotoNotFound() => notFound(ErrorCode.PhotoNotFound, "There is no such photo.");

    /// <summary>The file has more bytes than <see cref="PhotoSettings.MaxUploadSize"/>.</summary>
    public static AppException PhotoTooLarge() =>
        new AppException<ErrorCode>(ErrorCode.PhotoTooLarge, "The file is too large.", StatusCodes.Status413PayloadTooLarge);

    /// <summary>The member has <see cref="PhotoSettings.MaxPhotosPerMember"/> photos.</summary>
    public static AppException TooManyPhotos() => conflict(ErrorCode.TooManyPhotos, "There are as many photos as there can be.");

    /// <summary>The content is no JPEG, PNG or WebP, whatever the name of the file says.</summary>
    public static AppException PhotoNotAPicture() => badRequest(ErrorCode.PhotoNotAPicture, "The file is no JPEG, PNG or WebP picture.");

    /// <summary>More than <see cref="PhotoLimits.MaxPixels"/>.</summary>
    public static AppException PhotoTooManyPixels() => badRequest(ErrorCode.PhotoTooManyPixels,
        $"The picture has more than {PhotoLimits.MaxPixels / 1_000_000} million pixels. Make it smaller, for example 2560 pixels on its longer side.");

    /// <summary>The square is not inside the picture, or smaller than <see cref="PhotoLimits.MinCropSize"/>.</summary>
    public static AppException PhotoCropInvalid() => badRequest(ErrorCode.PhotoCropInvalid, "The square does not fit the picture.");

    /// <summary>The server is busy with the pictures of others.</summary>
    public static AppException ServerBusy() =>
        new LimitReachedException(ErrorCode.ServerBusy, "Too many pictures are being processed.", PhotoLimits.MaxWait);

    // Reports

    public static AppException ReportNotFound() => notFound(ErrorCode.ReportNotFound, "There is no such report.");

    public static AppException ReportTargetNotFound() => notFound(ErrorCode.ReportTargetNotFound, "What was reported does not exist.");

    public static AppException CannotReportOwn() => badRequest(ErrorCode.CannotReportOwn, "Nobody can report what is their own.");

    /// <summary>The member sent <see cref="ReportLimits.MaxPerDay"/> reports in the last 24 hours.</summary>
    /// <param name="retryAfter">The time until the oldest of them does not count any more.</param>
    public static AppException TooManyReports(TimeSpan retryAfter) =>
        new LimitReachedException(ErrorCode.TooManyReports, "Too many reports in a day.", retryAfter);

    /// <summary>The report is about the moderator who wants to close it, or about something of theirs.</summary>
    public static AppException CannotJudgeSelf() => forbidden(ErrorCode.CannotJudgeSelf, "Another moderator has to decide this.");

    /// <summary>Another moderator was faster.</summary>
    public static AppException ReportAlreadyClosed() => conflict(ErrorCode.ReportAlreadyClosed, "The report is closed.");

    private static AppException<ErrorCode> badRequest(ErrorCode code, string message) => new(code, message, StatusCodes.Status400BadRequest);

    private static AppException<ErrorCode> forbidden(ErrorCode code, string message) => new(code, message, StatusCodes.Status403Forbidden);

    private static AppException<ErrorCode> notFound(ErrorCode code, string message) => new(code, message, StatusCodes.Status404NotFound);

    private static AppException<ErrorCode> conflict(ErrorCode code, string message) => new(code, message, StatusCodes.Status409Conflict);

    private static AppException<ErrorCode> unavailable(ErrorCode code, string message) =>
        new(code, message, StatusCodes.Status503ServiceUnavailable);
}
