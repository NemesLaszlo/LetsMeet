namespace LetsMeet.Services.Moderation.Services;

/// <summary>The answer to a report that somebody has sent.</summary>
/// <param name="Id">The report.</param>
/// <param name="IsNew">False when this person has reported the thing before.</param>
public sealed record SavedReport(Guid Id, bool IsNew);
