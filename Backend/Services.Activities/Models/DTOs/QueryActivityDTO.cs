using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>Which activities to list. They come in the order of their start.</summary>
public class QueryActivityDTO
{
    /// <summary>Default: <c>All</c>.</summary>
    public ActivityFilter Filter { get; set; }

    /// <summary>The earliest start. Default: now.</summary>
    public DateTimeOffset? From { get; set; }

    /// <summary><c>nextCursor</c> of the last answer. Without it the list begins at the start.</summary>
    [StringLength(PageLimits.CursorLength)]
    public string? Cursor { get; set; }

    /// <summary>How many, from 1 to 50. Default: 20.</summary>
    [Range(1, PageLimits.MaxCount)]
    public int Count { get; set; } = PageLimits.DefaultCount;
}
