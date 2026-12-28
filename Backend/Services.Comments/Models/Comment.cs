using CommonLibraries;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Comments.Models;

/// <summary>A comment on an activity.</summary>
public class Comment : DbModel<Comment>
{
    /// <summary>Chosen by the browser, so a comment that is sent twice is stored once.</summary>
    public required Guid Id { get; init; }

    public required Guid ActivityId { get; init; }

    public required Guid AuthorId { get; init; }

    /// <summary>Plain text. Empty after the comment was removed.</summary>
    public required string Body { get; set; }

    /// <summary>Its place among everything that happened to the comments of the activity, see <see cref="Activity.CommentSequence"/>.</summary>
    public required long Sequence { get; init; }

    /// <summary>
    /// The place of its removal in the same count, or null. The row stays, so that a page that was offline learns which comment to take away.
    /// </summary>
    public long? RemovedSequence { get; set; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<Comment> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Body).HasMaxLength(CommentLimits.BodyLength);
        builder.HasOne<Activity>().WithMany().HasForeignKey(c => c.ActivityId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => new { c.ActivityId, c.Sequence }).IsUnique();
        // What was removed since a page last asked, and how many a member wrote in the last minute.
        builder.HasIndex(c => new { c.ActivityId, c.RemovedSequence });
        builder.HasIndex(c => new { c.AuthorId, c.CreatedAt });
    }
}
