using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Lets one request at a time change an activity, on all servers.</summary>
internal static class ActivityLock
{
    /// <summary>
    /// Begins a transaction. Each statement in it sees what others have committed by then: with the default of MySQL, one that waited for the
    /// lock would go on with what was there before.
    /// </summary>
    public static Task<IDbContextTransaction> BeginAsync(this IActivitiesDbContext db, CancellationToken cancelToken) =>
        db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);

    /// <summary>
    /// Holds the row of an activity until the transaction ends. Call it first in the transaction: when everybody begins with this row, nobody
    /// waits for somebody who waits for them.
    /// </summary>
    /// <remarks>It is an update that changes nothing, because that is the only lock that all four engines have.</remarks>
    public static Task LockAsync(this IActivitiesDbContext db, Guid id, CancellationToken cancelToken) =>
        db.Activities.Where(a => a.Id == id).ExecuteUpdateAsync(a => a.SetProperty(x => x.CommentSequence, x => x.CommentSequence), cancelToken);
}
