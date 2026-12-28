namespace LetsMeet.Services.Moderation.Models;

/// <summary>What a report is about. The names are stored, so an old one keeps its name for good.</summary>
public enum ReportKind
{
    Activity,
    Comment,
    Photo,
    Member
}
