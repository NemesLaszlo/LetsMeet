using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Members.Models.Follows;

/// <summary>One member follows another.</summary>
public class Follow : DbModel<Follow>
{
    /// <summary>Who follows.</summary>
    public required Guid FollowerId { get; init; }

    /// <summary>Who is followed.</summary>
    public required Guid FollowedId { get; init; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<Follow> builder)
    {
        // Following twice at the same moment gives one row.
        builder.HasKey(f => new { f.FollowerId, f.FollowedId });
        // The followers of a member, newest first.
        builder.HasIndex(f => new { f.FollowedId, f.CreatedAt });
    }
}
