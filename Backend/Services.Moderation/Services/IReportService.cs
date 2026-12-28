using LetsMeet.Services.Moderation.Models.DTOs;

namespace LetsMeet.Services.Moderation.Services;

/// <summary>What members tell the moderators.</summary>
public interface IReportService
{
    /// <summary>Stores a report. Everybody reports a thing once: the second time it is the first report again, whatever became of it.</summary>
    Task<SavedReport> CreateAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken);
}
