using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>Which activities of a member to list.</summary>
public class QueryMemberActivityDTO
{
    /// <summary>Default: <c>Upcoming</c>.</summary>
    public MemberActivityKind Kind { get; set; }

    /// <summary><c>nextCursor</c> of the last answer. Without it the list begins at the start.</summary>
    [StringLength(PageLimits.CursorLength)]
    public string? Cursor { get; set; }

    /// <summary>How many, from 1 to 50. Default: 20.</summary>
    [Range(1, PageLimits.MaxCount)]
    public int Count { get; set; } = PageLimits.DefaultCount;
}
