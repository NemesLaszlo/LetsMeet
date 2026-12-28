using CommonLibraries;
using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.App;
using LetsMeet.Services.App.Models.Jobs;
using LetsMeet.Services.Comments;
using LetsMeet.Services.Comments.Models;
using LetsMeet.Services.Email;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Members;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Moderation;
using LetsMeet.Services.Moderation.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Database;

/// <summary>
/// The tables of the application. Each service brings its own and an interface for them. The class for each engine below only
/// separates the migrations.
/// </summary>
public abstract class AppDb(DbContextOptions options) : AppDbContext(options), IJobRunDbContext, IEmailDbContext, IMembersDbContext,
    IActivitiesDbContext, ICommentsDbContext, IModerationDbContext
{
    public DbSet<JobRun> JobRuns => Set<JobRun>();

    public DbSet<OutgoingMail> OutgoingMails => Set<OutgoingMail>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Follow> Follows => Set<Follow>();

    public DbSet<Photo> Photos => Set<Photo>();

    public DbSet<FileCleanup> FileCleanups => Set<FileCleanup>();

    public DbSet<Activity> Activities => Set<Activity>();

    public DbSet<Attendance> Attendances => Set<Attendance>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<Report> Reports => Set<Report>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
        // By name, so a new value in the middle of an enum does not change what the old rows mean, and people can read the tables.
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }
}

public class SqliteDb(DbContextOptions<SqliteDb> options) : AppDb(options);

public class PostgresDb(DbContextOptions<PostgresDb> options) : AppDb(options);

public class SqlServerDb(DbContextOptions<SqlServerDb> options) : AppDb(options);

public class MySqlDb(DbContextOptions<MySqlDb> options) : AppDb(options);
