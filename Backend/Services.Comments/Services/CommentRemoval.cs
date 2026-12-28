using LetsMeet.Common.Services.Saving;
using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Services;
using LetsMeet.Services.Comments.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Comments.Services;

internal sealed class CommentRemoval(ICommentsDbContext db, IActivitiesDbContext activitiesDb) : ICommentRemoval
{
    public async Task<CommentRemovedDTO?> RemoveAsync(Guid id, CancellationToken cancelToken)
    {
        var there = db.Comments.Where(c => c.Id == id && c.RemovedSequence == null);

        // It never moves to another activity, so this can be read before the lock.
        var found = await there.Select(c => (Guid?)c.ActivityId).SingleOrDefaultAsync(cancelToken);
        if (found == null)
            return null;
        var activityId = found.Value;

        await using var transaction = db.Database.CurrentTransaction == null ? await activitiesDb.BeginAsync(cancelToken) : null;
        await activitiesDb.LockActivityAsync(activityId, cancelToken);
        if (!await there.AnyAsync(cancelToken))
            return null; // somebody else was faster

        var sequence = await activitiesDb.NextSequenceAsync(activityId, cancelToken);
        await there.ExecuteUpdateAsync(c => c.SetProperty(x => x.Body, "").SetProperty(x => x.RemovedSequence, sequence), cancelToken);

        if (transaction != null)
            await transaction.CommitAsync(cancelToken);

        return new CommentRemovedDTO { ActivityId = activityId, CommentId = id, Sequence = sequence };
    }
}
