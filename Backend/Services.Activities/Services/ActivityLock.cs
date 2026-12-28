using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Lets one request at a time change an activity, on all servers.</summary>
public static class ActivityLock
{
    /// <summary>
    /// Holds the row of an activity until the transaction ends. Call it first in the transaction: when everybody begins with this row, nobody
    /// waits for somebody who waits for them.
    /// </summary>
    /// <remarks>It is an update that changes nothing, because that is the only lock that all four engines have.</remarks>
    public static Task LockActivityAsync(this IActivitiesDbContext db, Guid id, CancellationToken cancelToken) =>
        db.Activities.Where(a => a.Id == id).ExecuteUpdateAsync(a => a.SetProperty(x => x.CommentSequence, x => x.CommentSequence), cancelToken);
}
