using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Members.Models.Photos;

/// <summary>A photo of a member. Its files are in the file store, in a folder of their own.</summary>
public class Photo : DbModel<Photo>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Whose it is.</summary>
    public required Guid MemberId { get; init; }

    /// <summary>The width of the large picture in pixels.</summary>
    public required int Width { get; init; }

    /// <summary>The height of the large picture in pixels.</summary>
    public required int Height { get; init; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<Photo> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        // The photos of a member, and which one becomes the main photo when the old one is deleted.
        builder.HasIndex(p => new { p.MemberId, p.CreatedAt });
    }
}
