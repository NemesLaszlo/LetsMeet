using LetsMeet.Common.Services.Saving;
using LetsMeet.Common.Settings;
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
    public async Task Another_error_is_not_taken_for_a_row_of_somebody_else()
    {
        await using var db = _database.Open();
        db.Comments.Add(TestRows.Comment(Guid.NewGuid(), 1)); // there is no such activity
        Assert.That(() => db.TrySaveAsync(() => Task.FromResult(false), CancellationToken.None), Throws.TypeOf<DbUpdateException>());
    }

    private async Task<bool> trySaveAsync(string job)
    {
        await using var db = _database.Open();
        db.JobRuns.Add(new JobRun { Job = job, LastClaim = TestRows.Now });
        return await db.TrySaveAsync(() => db.JobRuns.AnyAsync(r => r.Job == job), CancellationToken.None);
    }
}
