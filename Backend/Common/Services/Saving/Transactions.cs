using System.Data;
using CommonLibraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsMeet.Common.Services.Saving;

/// <summary>The one way to begin a transaction.</summary>
public static class Transactions
{
    /// <summary>Begins a transaction in which each statement sees what others have committed by then.</summary>
    /// <remarks>
    /// The default of MySQL is another one: a statement that waited for the row of somebody else would go on with what was there before.
    /// </remarks>
    public static Task<IDbContextTransaction> BeginAsync(this IDbContext db, CancellationToken cancelToken) =>
        db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
}
