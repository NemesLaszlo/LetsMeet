using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Services;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Comments.Services;

/// <summary>The numbers of what happens to the comments of an activity.</summary>
internal static class CommentSequence
{
    /// <summary>Takes the next number of <see cref="Activity.CommentSequence"/>.</summary>
    /// <remarks>
    /// Belongs into a transaction, behind <see cref="ActivityLock.LockActivityAsync"/>. The row is held until the commit, so a number that others can
    /// read comes with its comment and with all smaller numbers.
    /// </remarks>
    public static async Task<long> NextSequenceAsync(this IActivitiesDbContext db, Guid activityId, CancellationToken cancelToken)
    {
        var activity = db.Activities.Where(a => a.Id == activityId);
        await activity.ExecuteUpdateAsync(a => a.SetProperty(x => x.CommentSequence, x => x.CommentSequence + 1), cancelToken);
        return await activity.Select(a => a.CommentSequence).SingleAsync(cancelToken);
    }
}
