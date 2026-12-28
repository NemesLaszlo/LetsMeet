using CommonLibraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Activities.Models;

/// <summary>A member goes to an activity. The host has a row too.</summary>
public class Attendance : DbModel<Attendance>
{
    public required Guid ActivityId { get; init; }

    public required Guid MemberId { get; init; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<Attendance> builder)
    {
        // Joining twice at the same moment gives one row.
        builder.HasKey(a => new { a.ActivityId, a.MemberId });
        builder.HasOne<Activity>().WithMany().HasForeignKey(a => a.ActivityId).OnDelete(DeleteBehavior.Cascade);
        // The activities of a member.
        builder.HasIndex(a => new { a.MemberId, a.ActivityId });
    }
}
