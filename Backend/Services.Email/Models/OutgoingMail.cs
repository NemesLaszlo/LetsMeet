using CommonLibraries;
using LetsMeet.Common.Settings;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Email.Models;

/// <summary>
/// A mail about an activity that waits to be sent. It is written in the transaction of the change, so there is no change without its mails
/// and no mail about a change that did not happen. It holds all that the mail says, because the activity may be deleted by then.
/// </summary>
public class OutgoingMail : DbModel<OutgoingMail>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>The account that gets it. No foreign key: a mail that waits does not keep an account from being deleted.</summary>
    public required Guid ToAccountId { get; init; }

    /// <summary>The activity. No foreign key, because a mail about a deleted activity comes after it is gone.</summary>
    public required Guid ActivityId { get; init; }

    public required OutgoingMailKind Kind { get; init; }

    /// <summary>The title of the activity.</summary>
    public required string Title { get; init; }

    /// <summary>The start of the activity in UTC.</summary>
    public required DateTime StartsAt { get; init; }

    /// <summary>The time zone of the activity, a name of the IANA list.</summary>
    public required string TimeZone { get; init; }

    /// <summary>How often a server tried to send it.</summary>
    public int Attempts { get; set; }

    /// <summary>
    /// When the next try is due. A server takes the mail by moving this ahead, so no other one sends it too, and it is tried again when that
    /// server dies.
    /// </summary>
    public required DateTime NextAttemptAt { get; set; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<OutgoingMail> builder)
    {
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Kind).HasMaxLength(20);
        builder.Property(m => m.Title).HasMaxLength(ActivityLimits.TitleLength);
        builder.Property(m => m.TimeZone).HasMaxLength(ActivityLimits.TimeZoneLength);
        // A newer change replaces the mails that still wait, and the job looks for those that are due.
        builder.HasIndex(m => m.ActivityId);
        builder.HasIndex(m => m.NextAttemptAt);
    }
}
