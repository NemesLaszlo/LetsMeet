using CommonLibraries;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.App.Jobs;

/// <summary>The tables of the scheduled jobs.</summary>
public interface IJobRunDbContext : IDbContext
{
    DbSet<JobRun> JobRuns { get; }
}
