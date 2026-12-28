using LetsMeet.Common.Services.Accounts;
using LetsMeet.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Infrastructure;

// The names of tables and columns cannot be parameters. All of them are written here; every value is a parameter.
#pragma warning disable EF1002

/// <summary>
/// A stand-in for the accounts on every engine, in a table of its own. Nothing can be stored for an account that is not there, as with a
/// foreign key.
/// </summary>
internal sealed class TestAccounts(AppDb db) : IAccountQuery
{
    private const string Table = "TestAccounts";

    public IQueryable<AccountInfo> Accounts => db.Database.SqlQueryRaw<AccountInfo>($"SELECT * FROM {quote(db, Table)}");

    public static void Add(IServiceCollection services) => services.AddScoped<IAccountQuery, TestAccounts>();

    public static async Task CreateTableAsync(AppDb db)
    {
        var types = db.GetService<IRelationalTypeMappingSource>();
        var id = types.GetMapping(typeof(Guid)).StoreType + (db is MySqlDb ? " COLLATE ascii_general_ci" : "");
        var (text, flag) = (types.GetMapping(typeof(string)).StoreType, types.GetMapping(typeof(bool)).StoreType);
        await runAsync($"""
            CREATE TABLE {quote(db, Table)} ({quote(db, "Id")} {id} NOT NULL PRIMARY KEY, {quote(db, "UserName")} {text} NOT NULL,
            {quote(db, "DisplayName")} {text} NOT NULL, {quote(db, "ConfirmedEmail")} {text} NULL, {quote(db, "Disabled")} {flag} NOT NULL)
            """);
        foreach (var (table, column) in new[]
        {
            ("Activities", "HostId"), ("Attendances", "MemberId"), ("Comments", "AuthorId"), ("Members", "Id"), ("Photos", "MemberId"),
            ("Follows", "FollowerId"), ("Follows", "FollowedId"), ("Reports", "ReporterId"), ("Reports", "ReportedMemberId")
        })
            // SQLite adds no foreign key to a table that is there.
            await runAsync(db is SqliteDb
                ? $"""
                    CREATE TRIGGER {table}_{column} BEFORE INSERT ON {table} WHEN NEW.{column} IS NOT NULL
                    AND NOT EXISTS (SELECT 1 FROM {Table} WHERE Id = NEW.{column})
                    BEGIN SELECT RAISE(ABORT, 'FOREIGN KEY constraint failed'); END
                    """
                : $"""
                    ALTER TABLE {quote(db, table)} ADD CONSTRAINT {quote(db, $"FK_{table}_{column}_{Table}")}
                    FOREIGN KEY ({quote(db, column)}) REFERENCES {quote(db, Table)} ({quote(db, "Id")})
                    """);

        Task<int> runAsync(string sql) => db.Database.ExecuteSqlRawAsync(sql);
    }

    public static Task AddAsync(AppDb db, AccountInfo account) => db.Database.ExecuteSqlRawAsync(
        $"INSERT INTO {quote(db, Table)} ({string.Join(", ", new[] { "Id", "UserName", "DisplayName", "ConfirmedEmail", "Disabled" }.Select(c => quote(db, c)))}) VALUES ({{0}}, {{1}}, {{2}}, {{3}}, {{4}})",
        account.Id, account.UserName, account.DisplayName, account.ConfirmedEmail!, account.Disabled);

    public static Task DisableAsync(AppDb db, Guid id) =>
        db.Database.ExecuteSqlRawAsync($"UPDATE {quote(db, Table)} SET {quote(db, "Disabled")} = {{0}} WHERE {quote(db, "Id")} = {{1}}", true, id);

    /// <summary>
    /// Holds an account until the transaction ends, as its deletion does first: nobody can add a row with a foreign key to it any more.
    /// PostgreSQL holds them up only for this kind of lock.
    /// </summary>
    public static Task LockAsync(AppDb db, Guid id) => db.Database.ExecuteSqlRawAsync(db is PostgresDb
        ? $"SELECT 1 FROM {quote(db, Table)} WHERE {quote(db, "Id")} = {{0}} FOR UPDATE"
        : $"UPDATE {quote(db, Table)} SET {quote(db, "UserName")} = {quote(db, "UserName")} WHERE {quote(db, "Id")} = {{0}}", id);

    public static Task DeleteAsync(AppDb db, Guid id) =>
        db.Database.ExecuteSqlRawAsync($"DELETE FROM {quote(db, Table)} WHERE {quote(db, "Id")} = {{0}}", id);

    private static string quote(AppDb db, string name) => db.GetService<ISqlGenerationHelper>().DelimitIdentifier(name);
}
