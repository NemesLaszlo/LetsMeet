namespace LetsMeet.Common;

/// <summary>The errors that a caller can tell apart.</summary>
/// <remarks>The frontend chooses its text by them, so names are only added. <see cref="Errors"/> has a method for each, with text and status.</remarks>
public enum ErrorCode
{
    Unexpected,
    InvalidInput,
    LoginRequired,
    Forbidden,
    NotFound,
    FileStoreUnavailable,

    // Activities
    ActivityNotFound,
    NotHost,
    InvalidTimeZone,
    InvalidLocalTime,
    StartInPast,
    TooManyActivities,
    ActivityCanceled,
    ActivityStarted,
    HostCannotLeave,

    // Comments
    CommentNotFound,
    CommentIdTaken,
    TooManyComments,

    // Members and their photos
    MemberNotFound,
    CannotFollowSelf,
    PhotoNotFound,
    PhotoTooLarge,
    TooManyPhotos,
    PhotoNotAPicture,
    PhotoTooManyPixels,
    PhotoCropInvalid,
    ServerBusy,

    // Reports
    ReportNotFound,
    ReportTargetNotFound,
    CannotReportOwn,
    TooManyReports,
    CannotJudgeSelf,
    ReportAlreadyClosed
}
