using LetsMeet.Services.Moderation.Models.DTOs;

namespace LetsMeet.Services.Moderation.Services;

/// <summary>What members tell the moderators.</summary>
public interface IReportService
{
    /// <summary>Stores a report. Everybody reports a thing once: the second time it is the first report again, whatever became of it.</summary>
    /// <returns>The id of the report, and false when it was stored before.</returns>
    Task<(Guid Id, bool IsNew)> CreateAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken);
}
