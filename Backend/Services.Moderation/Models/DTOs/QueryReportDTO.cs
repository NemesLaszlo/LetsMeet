using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Moderation.Models.DTOs;

/// <summary>Which reports to list.</summary>
public class QueryReportDTO : QueryPageDTO
{
    /// <summary>Default: <c>Open</c>.</summary>
    public ReportState State { get; set; }
}
