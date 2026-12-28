using CommonLibraries;
using LetsMeet.Common.Settings;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Moderation.Models;

/// <summary>A member tells the moderators about something. It stays after the thing and the people are gone.</summary>
public class Report : DbModel<Report>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Who sent it. Null after that account was deleted.</summary>
    public Guid? ReporterId { get; set; }

    /// <summary>The member whom it concerns: the host, author or owner of the thing. Null after that account was deleted.</summary>
    public Guid? ReportedMemberId { get; set; }

    public required ReportKind Kind { get; init; }

    /// <summary>
    /// The id of the activity, comment, photo or member. No foreign key, because it points to four tables and the thing can be deleted.
    /// </summary>
    public required Guid TargetId { get; init; }

    public required ReportReason Reason { get; init; }

    /// <summary>What the reporter wrote, perhaps empty.</summary>
    public string Text { get; init; } = "";

    public ReportState State { get; set; }

    public ReportResolution Resolution { get; set; }

    public required DateTime CreatedAt { get; init; }

    public DateTime? ClosedAt { get; set; }

    /// <summary>The moderator. No foreign key: a report does not keep the account of a moderator from being deleted.</summary>
    public Guid? ClosedById { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Report> builder)
    {
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Kind).HasMaxLength(20);
        builder.Property(r => r.Reason).HasMaxLength(20);
        builder.Property(r => r.Text).HasMaxLength(ReportLimits.TextLength);
        builder.Property(r => r.State).HasMaxLength(20);
        builder.Property(r => r.Resolution).HasMaxLength(20);
        // Everybody reports a thing once. Rows without a reporter do not count as the same.
        builder.HasIndex(r => new { r.ReporterId, r.Kind, r.TargetId }).IsUnique();
        // The list of the moderators, all reports about one thing, and those about a member whose account is deleted.
        builder.HasIndex(r => new { r.State, r.CreatedAt });
        builder.HasIndex(r => new { r.Kind, r.TargetId });
        builder.HasIndex(r => r.ReportedMemberId);
    }
}
