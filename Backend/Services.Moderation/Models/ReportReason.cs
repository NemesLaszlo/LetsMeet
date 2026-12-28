namespace LetsMeet.Services.Moderation.Models;

/// <summary>Why somebody reports something. The names are stored, so an old one keeps its name for good.</summary>
public enum ReportReason
{
    Spam,
    Harassment,
    Inappropriate,
    Other
}
