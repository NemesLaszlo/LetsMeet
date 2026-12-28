using CommonLibraries;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Photos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Members.Models.Members;

/// <summary>
/// What an account adds for LetsMeet. The row is made at the first change. Until then there is none, and the defaults here hold: so
/// everybody is a full member, however the account was made.
/// </summary>
public class Member : DbModel<Member>
{
    /// <summary>The id of the account.</summary>
    public required Guid Id { get; init; }

    /// <summary>What the member writes about themselves.</summary>
    public string Bio { get; set; } = "";

    /// <summary>Whether mails tell about changes of the activities that the member attends.</summary>
    public bool NotifyByEmail { get; set; } = true;

    /// <summary>The photo that lists show.</summary>
    public Guid? MainPhotoId { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Member> builder)
    {
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Bio).HasMaxLength(MemberLimits.BioLength);
        builder.HasOne<Photo>().WithMany().HasForeignKey(m => m.MainPhotoId).OnDelete(DeleteBehavior.NoAction);
    }
}
