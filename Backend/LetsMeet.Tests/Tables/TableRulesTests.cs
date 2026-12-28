using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Tables;

/// <summary>What the database itself does, whatever goes wrong in the code.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class TableRulesTests(InternalDbType type)
{
    private TestEngineDatabase _database = null!;

    [OneTimeSetUp]
    public async Task Migrate()
    {
        _database = new TestEngineDatabase(type);
        await _database.MigrateAsync();
    }

    [OneTimeTearDown]
    public async Task Delete()
    {
        if (_database != null) // null when this engine is left out
            await _database.DisposeAsync();
    }

    [Test]
    public async Task What_can_be_there_once_is_refused_the_second_time()
    {
        var activity = TestRows.Activity();
        await saveAsync(activity);
        var (id, other) = (Guid.NewGuid(), Guid.NewGuid());
        var rows = new Dictionary<string, Func<object>>
        {
            ["a member"] = () => new Member { Id = id },
            ["somebody who follows"] = () => new Follow { FollowerId = id, FollowedId = other, CreatedAt = TestRows.Now },
            ["somebody who joins"] = () => new Attendance { ActivityId = activity.Id, MemberId = id, CreatedAt = TestRows.Now },
            ["the id of a comment"] = () => TestRows.Comment(activity.Id, Random.Shared.NextInt64(1000, long.MaxValue), id),
            ["the number of a comment"] = () => TestRows.Comment(activity.Id, 1),
            ["a report"] = () => TestRows.Report(id, other)
        };
        Assert.Multiple(() =>
        {
            foreach (var (what, row) in rows)
            {
                Assert.That(() => saveAsync(row()), Throws.Nothing, what);
                Assert.That(() => saveAsync(row()), Throws.TypeOf<DbUpdateException>().With.InnerException.Message.Contains("unique").IgnoreCase
                    .Or.InnerException.Message.Contains("duplicate").IgnoreCase, what);
            }
        });
    }

    [Test]
    public async Task Reports_of_deleted_accounts_about_one_thing_can_stay()
    {
        var target = Guid.NewGuid();
        await saveAsync(TestRows.Report(null, target), TestRows.Report(null, target));
        await using var db = _database.Open();
        Assert.That(await db.Reports.CountAsync(r => r.TargetId == target), Is.EqualTo(2));
    }

    [Test]
    public async Task A_deleted_activity_takes_attendance_and_comments_along_and_leaves_reports()
    {
        var (activity, other) = (TestRows.Activity(), TestRows.Activity());
        await saveAsync(activity, other, new Attendance { ActivityId = activity.Id, MemberId = activity.HostId, CreatedAt = TestRows.Now },
            new Attendance { ActivityId = other.Id, MemberId = activity.HostId, CreatedAt = TestRows.Now }, TestRows.Comment(activity.Id, 1),
            TestRows.Comment(other.Id, 1), TestRows.Report(Guid.NewGuid(), activity.Id));
        await using var db = _database.Open();
        await db.Activities.Where(a => a.Id == activity.Id).ExecuteDeleteAsync();
        Assert.That(await db.Attendances.Where(a => a.MemberId == activity.HostId).Select(a => a.ActivityId).ToArrayAsync(), Is.EqualTo(new[] { other.Id }));
        Assert.That(await db.Comments.CountAsync(c => c.ActivityId == activity.Id), Is.Zero);
        Assert.That(await db.Comments.CountAsync(c => c.ActivityId == other.Id), Is.EqualTo(1));
        Assert.That(await db.Reports.CountAsync(r => r.TargetId == activity.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task What_belongs_to_nothing_is_refused()
    {
        var photo = TestRows.Photo(Guid.NewGuid());
        await saveAsync(photo);
        await saveAsync(new Member { Id = photo.MemberId, MainPhotoId = photo.Id });
        Assert.That(() => saveAsync(new Attendance { ActivityId = Guid.NewGuid(), MemberId = photo.MemberId, CreatedAt = TestRows.Now }),
            Throws.TypeOf<DbUpdateException>(), "joining an activity that was just deleted");
        Assert.That(() => saveAsync(TestRows.Comment(Guid.NewGuid(), 1)), Throws.TypeOf<DbUpdateException>(), "a comment on it");
        await using var db = _database.Open();
        Assert.That(() => db.Photos.Where(p => p.Id == photo.Id).ExecuteDeleteAsync(), Throws.InstanceOf<System.Data.Common.DbException>(), "the main photo");
    }

    [Test]
    public async Task Values_come_back_as_they_were_saved()
    {
        var (activity, mail) = (TestRows.Activity(), TestRows.Mail());
        await saveAsync(activity, mail);
        await using var db = _database.Open();
        var read = await db.Activities.SingleAsync(a => a.Id == activity.Id);
        Assert.That(read.Venue, Is.EqualTo(activity.Venue), "with a character of four bytes and more");
        Assert.That((read.Category, read.StartsAt, read.StartsAt.Kind), Is.EqualTo((activity.Category, activity.StartsAt, DateTimeKind.Utc)));
        Assert.That(await db.OutgoingMails.Where(m => m.NextAttemptAt <= TestRows.Now && m.Kind == mail.Kind).CountAsync(m => m.Id == mail.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task An_enum_is_stored_by_its_name()
    {
        var report = TestRows.Report(null, Guid.NewGuid());
        await saveAsync(report);
        await using var db = _database.Open();
        var stored = await db.Reports.Where(r => r.Id == report.Id).Select(r => new { Kind = (string)(object)r.Kind, State = (string)(object)r.State }).SingleAsync();
        Assert.That((stored.Kind, stored.State), Is.EqualTo((nameof(ReportKind.Comment), nameof(ReportState.Open))));
    }

    private async Task saveAsync(params object[] rows)
    {
        await using var db = _database.Open();
        db.AddRange(rows);
        await db.SaveChangesAsync();
    }
}
