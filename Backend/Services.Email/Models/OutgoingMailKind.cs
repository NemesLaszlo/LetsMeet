namespace LetsMeet.Services.Email.Models;

/// <summary>What a mail tells about an activity. The names are stored, so an old one keeps its name for good.</summary>
public enum OutgoingMailKind
{
    /// <summary>The host canceled it.</summary>
    Canceled,

    /// <summary>The host took the cancellation back.</summary>
    Reactivated,

    /// <summary>Its time or place is another one.</summary>
    Changed,

    /// <summary>It was deleted.</summary>
    Removed
}
