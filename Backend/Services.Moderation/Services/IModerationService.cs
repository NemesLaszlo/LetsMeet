using CommonLibraries;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;

namespace LetsMeet.Services.Moderation.Services;

/// <summary>What moderators see and do. Whoever calls it has checked the permission.</summary>
public interface IModerationService
{
    Task<ModerationSummaryDTO> GetSummaryAsync(CancellationToken cancelToken);

    /// <summary>One page of the reports, oldest first.</summary>
    Task<PaginationDTO<ReportSummaryDTO>> ListReportsAsync(QueryReportDTO query, CancellationToken cancelToken);

    /// <summary>One report. When it is about the moderator who asks, it does not say who sent it or what they wrote.</summary>
    Task<ReportDTO> GetReportAsync(Guid id, Guid moderatorId, CancellationToken cancelToken);

    /// <summary>
    /// Closes a report and all other open ones about the same thing. With <see cref="ReportResolution.Removed"/> the thing goes in the same
    /// transaction. Of two moderators at the same moment one decides, and nothing of the other one stays.
    /// </summary>
    /// <param name="id">The report.</param>
    /// <param name="moderatorId">Who decides.</param>
    /// <param name="mayJudgeSelf">
    /// Whether they may also close a report about themselves or something of theirs. Administrators may: there is always one, so no report
    /// stays open for good.
    /// </param>
    /// <param name="resolution">What they decided.</param>
    /// <param name="cancelToken">Stops the work.</param>
    Task CloseReportAsync(Guid id, Guid moderatorId, bool mayJudgeSelf, ReportResolution resolution, CancellationToken cancelToken);

    /// <summary>Clears what a member wrote about themselves, also while the account is disabled.</summary>
    Task ClearBioAsync(Guid memberId, CancellationToken cancelToken);
}
