using LetsMeet.Services.Members.Models.Photos;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Photos;

internal sealed class PhotoRemoval(IMembersDbContext db, TimeProvider time) : IPhotoRemoval
{
    public async Task<FileCleanup?> RemoveAsync(Guid id, CancellationToken cancelToken)
    {
        // The owner of a photo never changes, so this can be read before the lock.
        if (await db.Photos.Where(p => p.Id == id).Select(p => (Guid?)p.MemberId).SingleOrDefaultAsync(cancelToken) is not { } memberId)
            return null;
        await using var transaction = db.Database.CurrentTransaction == null ? await db.BeginAsync(cancelToken) : null;
        await db.LockPhotosAsync(memberId, cancelToken);
        var next = await db.Photos.Where(p => p.MemberId == memberId && p.Id != id)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(cancelToken);
        // Before the photo, because the database does not delete one that is still the main photo.
        await db.Members.Where(m => m.Id == memberId && m.MainPhotoId == id).ExecuteUpdateAsync(m => m.SetProperty(x => x.MainPhotoId, next), cancelToken);
        if (await db.Photos.Where(p => p.Id == id).ExecuteDeleteAsync(cancelToken) == 0)
            return null; // somebody else was faster
        var cleanup = new FileCleanup { Path = PhotoFiles.FolderOf(memberId, id), CreatedAt = time.GetUtcNow().UtcDateTime };
        db.FileCleanups.Add(cleanup);
        await db.SaveChangesAsync(cancelToken);
        if (transaction != null)
            await transaction.CommitAsync(cancelToken);
        return cleanup;
    }
}
