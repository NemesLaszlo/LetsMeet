using LetsMeet.Common.Settings;
using LetsMeet.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace LetsMeet.Tests.Tables;

/// <summary>What the tables look like. The migrations fit them, which <see cref="DatabaseTests"/> checks.</summary>
[TestFixture(InternalDbType.Sqlite, "Data Source=x.db")]
[TestFixture(InternalDbType.Postgres, "Host=x")]
[TestFixture(InternalDbType.MsSql, "Server=x")]
[TestFixture(InternalDbType.MySql, "Server=x")]
[Parallelizable(ParallelScope.All)]
public sealed class TableModelTests(InternalDbType type, string connection)
{
    private IReadOnlyList<IEntityType> _tables = null!;

    [OneTimeSetUp]
    public void Read()
    {
        using var db = AppDbFactory.Create(new(type, connection, null));
        _tables = [.. db.GetService<IDesignTimeModel>().Model.GetEntityTypes()];
    }

    [Test]
    public void Every_table_has_its_key() => Assert.That(_tables.Select(t => $"{t.GetTableName()}: {names(t.FindPrimaryKey()!.Properties)}"), Is.EquivalentTo(new[]
    {
        "JobRuns: Job", "Members: Id", "Follows: FollowerId, FollowedId", "Photos: Id", "FileCleanups: Id", "Activities: Id",
        "Attendances: ActivityId, MemberId", "Comments: Id", "Reports: Id", "OutgoingMails: Id"
    }));

    [Test]
    public void Every_table_has_its_indexes() => Assert.That(_tables.SelectMany(t => t.GetIndexes())
        .Select(i => $"{i.DeclaringEntityType.GetTableName()}: {names(i.Properties)}{(i.IsUnique ? " (unique)" : "")}"), Is.EquivalentTo(new[]
    {
        "Members: MainPhotoId", // of the foreign key
        "Follows: FollowedId, CreatedAt",
        "Photos: MemberId, CreatedAt",
        "Activities: StartsAt, Id", "Activities: HostId, StartsAt", "Activities: HostId, CreatedAt",
        "Attendances: MemberId, ActivityId",
        "Comments: ActivityId, Sequence (unique)", "Comments: ActivityId, RemovedSequence", "Comments: AuthorId, CreatedAt",
        "Reports: ReporterId, Kind, TargetId (unique)", "Reports: State, CreatedAt", "Reports: Kind, TargetId", "Reports: ReportedMemberId",
        "OutgoingMails: ActivityId", "OutgoingMails: NextAttemptAt"
    }));

    // Everything else that goes with an account or an activity is deleted by code, because it also has files and mails.
    [Test]
    public void Only_attendance_and_comments_go_with_their_activity() => Assert.That(_tables.SelectMany(t => t.GetForeignKeys())
        .Select(f => $"{f.DeclaringEntityType.GetTableName()}: {names(f.Properties)} -> {f.PrincipalEntityType.GetTableName()}, {f.DeleteBehavior}"),
        Is.EquivalentTo(new[]
        {
            "Members: MainPhotoId -> Photos, NoAction", "Attendances: ActivityId -> Activities, Cascade", "Comments: ActivityId -> Activities, Cascade"
        }));

    [Test]
    public void The_database_command_can_copy_every_table()
    {
        // It copies with the properties of the classes and with the old keys.
        var columns = _tables.SelectMany(t => t.GetProperties()).ToArray();
        Assert.That(columns.Where(p => p.IsShadowProperty()).Select(nameOf), Is.Empty);
        Assert.That(columns.Where(p => p.ValueGenerated != ValueGenerated.Never).Select(nameOf), Is.Empty);
    }

    [Test]
    public void Every_text_has_a_length_and_every_name_of_an_enum_fits()
    {
        var columns = _tables.SelectMany(t => t.GetProperties())
            .Select(p => (Name: nameOf(p), Type: Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType, Length: p.GetMaxLength())).ToArray();
        Assert.That(columns.Where(c => (c.Type == typeof(string) || c.Type.IsEnum) && c.Length == null).Select(c => c.Name), Is.Empty);
        var enums = columns.Where(c => c.Type.IsEnum).ToArray();
        Assert.That(enums, Has.Length.EqualTo(6));
        Assert.That(enums.Where(c => Enum.GetNames(c.Type).Max(name => name.Length) > c.Length).Select(c => c.Name), Is.Empty);
    }

    private static string names(IEnumerable<IReadOnlyProperty> properties) => string.Join(", ", properties.Select(p => p.Name));

    private static string nameOf(IReadOnlyProperty property) => $"{property.DeclaringType.ClrType.Name}.{property.Name}";
}
