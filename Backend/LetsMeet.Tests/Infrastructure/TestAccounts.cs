using LetsMeet.Common.Services.Accounts;
using LetsMeet.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>A stand-in for the accounts, in a table of its own. For SQLite.</summary>
internal sealed class TestAccounts(AppDb db) : IAccountQuery
{
    public IQueryable<AccountInfo> Accounts => db.Database.SqlQueryRaw<AccountInfo>("SELECT * FROM TestAccounts");

    public static void Add(IServiceCollection services) => services.AddScoped<IAccountQuery, TestAccounts>();

    public static async Task CreateAsync(AppDb db, params AccountInfo[] accounts)
    {
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE TestAccounts (Id TEXT PRIMARY KEY, UserName TEXT NOT NULL, DisplayName TEXT NOT NULL, ConfirmedEmail TEXT, Disabled INTEGER NOT NULL)");
        foreach (var account in accounts)
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO TestAccounts VALUES ({account.Id}, {account.UserName}, {account.DisplayName}, {account.ConfirmedEmail}, {account.Disabled})");
    }
}
