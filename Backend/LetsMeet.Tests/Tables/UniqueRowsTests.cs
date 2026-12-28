using LetsMeet.Common.Services.Saving;
using LetsMeet.Common.Settings;
using LetsMeet.Database;
using LetsMeet.Services.App.Models.Jobs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Tables;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class UniqueRowsTests(InternalDbType type)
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
    public async Task Of_two_who_wait_for_a_third_one_that_gives_up_one_saves_the_row()
    {
        // MySQL ends one of the two as a deadlock, but not every time.
        for (var round = 0; round < 5; round++)
        {
            var job = $"round {round}";
            await using var third = _database.Open();
            await using var transaction = await third.BeginAsync(CancellationToken.None);
            third.JobRuns.Add(new JobRun { Job = job, LastClaim = TestRows.Now });
            await third.SaveChangesAsync();

            var saved = Enumerable.Range(0, 2).Select(_ => Task.Run(() => trySaveAsync(job))).ToArray();
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            Assert.That(saved.Any(s => s.IsCompleted), Is.False, "nobody waited for the third one");

            await transaction.RollbackAsync();
            Assert.That(await Task.WhenAll(saved), Is.EquivalentTo(new[] { true, false }));
        }
    }

    [Test]
    public async Task A_save_that_the_database_ends_as_a_deadlock_is_done_again()
    {
        if (type == InternalDbType.Sqlite)
            Assert.Ignore("Only one transaction writes at a time, so none can wait for another in a circle.");

        await saveInDeadlockAsync(db => db.SaveDespiteDeadlocksAsync(CancellationToken.None));
        await saveInDeadlockAsync(async db => Assert.That(await db.TrySaveAsync(() => Task.FromResult(false), CancellationToken.None), Is.True));
    }

    [Test]
    public async Task Another_error_is_not_taken_for_a_row_of_somebody_else()
    {
        await using var db = _database.Open();
        db.Comments.Add(TestRows.Comment(Guid.NewGuid(), 1)); // there is no such activity
        Assert.That(() => db.TrySaveAsync(() => Task.FromResult(false), CancellationToken.None), Throws.TypeOf<DbUpdateException>());
    }

    /// <summary>Saves two rows while another transaction has the second one and then wants the first one, too.</summary>
    private async Task saveInDeadlockAsync(Func<AppDb, Task> save)
    {
        var (first, second) = ($"a {Guid.NewGuid()}", $"b {Guid.NewGuid()}");
        await using var other = _database.Open();
        await using var transaction = await TestEngineDatabase.BeginWinnerAsync(other);
        await addAsync(other, second);
        await using var db = _database.Open();
        db.JobRuns.AddRange(new JobRun { Job = first, LastClaim = TestRows.Now }, new JobRun { Job = second, LastClaim = TestRows.Now });
        var saving = Task.Run(() => save(db));
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        Assert.That(saving.IsCompleted, Is.False, "it did not wait for the second row");

        await addAsync(other, first);
        await transaction.RollbackAsync();
        await saving;
        Assert.That(await db.JobRuns.CountAsync(r => r.Job == first || r.Job == second), Is.EqualTo(2));
    }

    private static async Task addAsync(AppDb db, string job)
    {
        db.JobRuns.Add(new JobRun { Job = job, LastClaim = TestRows.Now });
        await db.SaveChangesAsync();
    }

    private async Task<bool> trySaveAsync(string job)
    {
        await using var db = _database.Open();
        db.JobRuns.Add(new JobRun { Job = job, LastClaim = TestRows.Now });
        return await db.TrySaveAsync(() => db.JobRuns.AnyAsync(r => r.Job == job), CancellationToken.None);
    }
}
