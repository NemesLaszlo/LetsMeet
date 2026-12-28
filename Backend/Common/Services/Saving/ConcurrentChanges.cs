using System.Data.Common;
using System.Globalization;
using CommonLibraries;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LetsMeet.Common.Services.Saving;

/// <summary>
/// For changes that the database refuses because somebody else changes the same rows at the same moment. The whole transaction can be
/// repeated then.
/// </summary>
public static class ConcurrentChanges
{
    /// <summary>How often a change is tried before the application gives up.</summary>
    public const int MostTries = 5;

    /// <summary>
    /// True when two transactions waited for each other and the database ended this one. Never on SQLite, where only one writes at a time.
    /// EF Core can put this error into an <see cref="InvalidOperationException"/>, so a catch block for database errors alone misses it.
    /// </summary>
    public static bool IsDeadlock(this Exception exception)
    {
        var error = exception.GetInnerException<DbException>();
        return error?.GetType().Name switch
        {
            null or "SqliteException" => false,
            "SqlException" => numberOf(error, "Number") == 1205,
            "MySqlException" => numberOf(error, "Number") == 1213,
            _ => error.SqlState == "40P01"
        };
    }

    /// <summary>
    /// Saves the changes of the context, and tries again when the database ended them as a deadlock. Call it outside a transaction, because
    /// the deadlock ends that one too.
    /// </summary>
    public static async Task SaveDespiteDeadlocksAsync(this IDbContext db, CancellationToken cancelToken)
    {
        for (var tries = 1; tries < MostTries; tries++)
        {
            try
            {
                await db.SaveChangesAsync(cancelToken);
                return;
            }
            catch (Exception ex) when (ex.IsDeadlock())
            {
                // Nothing was saved, and the context still has the changes.
            }
        }
        await db.SaveChangesAsync(cancelToken);
    }

    /// <summary>
    /// Runs a transaction, and runs it again from its beginning when the database ended it as a deadlock. The context forgets everything
    /// before each new try, so the transaction has to add its rows itself.
    /// </summary>
    /// <param name="db">The context.</param>
    /// <param name="transaction">Begins a transaction, changes something and commits it.</param>
    public static async Task<T> RunDespiteDeadlocksAsync<T>(this IDbContext db, Func<Task<T>> transaction)
    {
        for (var tries = 1; tries < MostTries; tries++)
        {
            try
            {
                return await transaction();
            }
            catch (Exception ex) when (ex.IsDeadlock())
            {
                db.ForgetChanges();
            }
        }
        return await transaction();
    }

    /// <summary>Forgets the changes of a transaction that failed. Otherwise the next save would write them too.</summary>
    public static void ForgetChanges(this IDbContext db) => db.Database.GetService<ICurrentDbContext>().Context.ChangeTracker.Clear();

    // By name, because this project does not know the providers of the databases.
    private static int numberOf(DbException error, string property) =>
        Convert.ToInt32(error.GetType().GetProperty(property)?.GetValue(error), CultureInfo.InvariantCulture);
}
