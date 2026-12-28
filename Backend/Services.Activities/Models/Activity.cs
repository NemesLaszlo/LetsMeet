using CommonLibraries;
using LetsMeet.Common.Settings;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsMeet.Services.Activities.Models;

/// <summary>Something to do together, at a place and a time.</summary>
/// <remarks>
/// The host, attendees and a second server can act at the same moment. So a change is one <c>ExecuteUpdateAsync</c> with its rule in the
/// condition (the host; not started; for an edit also not canceled), and the number of rows says whether it was allowed.
/// </remarks>
public class Activity : DbModel<Activity>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>The member who created it. The host also has a row in <see cref="Attendance"/>.</summary>
    public required Guid HostId { get; init; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public required ActivityCategory Category { get; set; }

    public required string City { get; set; }

    public required string Venue { get; set; }

    /// <summary>In UTC and whole minutes. What the host entered follows from this and <see cref="TimeZone"/>.</summary>
    public required DateTime StartsAt { get; set; }

    /// <summary>The time zone of the place, a name of the IANA list such as <c>America/New_York</c>.</summary>
    public required string TimeZone { get; set; }

    /// <summary>Null while it takes place.</summary>
    public DateTime? CanceledAt { get; set; }

    /// <summary>
    /// The number of the last thing that happened to the comments. Each new and each removed comment takes the next one, and holds this row
    /// until its commit. So whoever has read up to a number has missed nothing before it.
    /// </summary>
    public long CommentSequence { get; set; }

    /// <summary>How often the attendees were mailed.</summary>
    public int MailRounds { get; set; }

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Activity> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Title).HasMaxLength(ActivityLimits.TitleLength);
        builder.Property(a => a.Description).HasMaxLength(ActivityLimits.DescriptionLength);
        builder.Property(a => a.Category).HasMaxLength(20);
        builder.Property(a => a.City).HasMaxLength(ActivityLimits.CityLength);
        builder.Property(a => a.Venue).HasMaxLength(ActivityLimits.VenueLength);
        builder.Property(a => a.TimeZone).HasMaxLength(ActivityLimits.TimeZoneLength);
        // The list, the activities of a host, and how many the host created today.
        builder.HasIndex(a => new { a.StartsAt, a.Id });
        builder.HasIndex(a => new { a.HostId, a.StartsAt });
        builder.HasIndex(a => new { a.HostId, a.CreatedAt });
    }
}
