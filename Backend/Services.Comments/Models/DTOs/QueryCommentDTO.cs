using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>Which comments to list.</summary>
public class QueryCommentDTO
{
    /// <summary>Only those with a smaller <c>sequence</c>. Without it, the newest.</summary>
    [Range(0, long.MaxValue)]
    public long? Before { get; set; }

    /// <summary>How many, from 1 to 100. Default: 50.</summary>
    [Range(1, CommentLimits.MaxCount)]
    public int Count { get; set; } = CommentLimits.DefaultCount;
}
