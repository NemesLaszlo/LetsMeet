using LetsMeet.Common.Services.Saving;
using LetsMeet.Services.Email.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities.Services;

internal sealed class ActivityRemoval(IActivitiesDbContext db, AttendeeMails mails, TimeProvider time) : IActivityRemoval
{
    public async Task<bool> RemoveAsync(Guid id, Guid actorId, CancellationToken cancelToken)
    {
        await using var transaction = db.Database.CurrentTransaction == null ? await db.BeginAsync(cancelToken) : null;
        await db.LockActivityAsync(id, cancelToken);

        var activity = await db.Activities.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancelToken);
        if (activity == null)
            return false;

        if (activity.CanceledAt == null && activity.StartsAt > time.GetUtcNow().UtcDateTime)
            await mails.WriteRoundAsync(activity, OutgoingMailKind.Removed, actorId, cancelToken);

        // The database deletes attendance and comments with it.
        await db.Activities.Where(a => a.Id == id).ExecuteDeleteAsync(cancelToken);

        if (transaction != null)
            await transaction.CommitAsync(cancelToken);

        return true;
    }
}
