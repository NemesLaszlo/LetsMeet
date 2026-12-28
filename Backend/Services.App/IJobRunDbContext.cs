using CommonLibraries;
using LetsMeet.Services.App.Models.Jobs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.App;

/// <summary>The tables of the scheduled jobs.</summary>
public interface IJobRunDbContext : IDbContext
{
    DbSet<JobRun> JobRuns { get; }
}
