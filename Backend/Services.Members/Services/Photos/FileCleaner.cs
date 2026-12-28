using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Services.Members.Models.Photos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Services.Members.Services.Photos;

internal sealed class FileCleaner(IMembersDbContext db, IFileStore files, ILogger<FileCleaner> log) : IFileCleaner
{
    public async Task DeleteAsync(FileCleanup cleanup)
    {
        try
        {
            await files.DeleteFolderAsync(cleanup.Path, CancellationToken.None);
            // The job of another server can have done the same meanwhile, so it is no error when the row is gone.
            await db.FileCleanups.Where(c => c.Id == cleanup.Id).ExecuteDeleteAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The folder {Folder} could not be deleted from the file store. Nobody can see its files. The next try is within an hour. "
                + "If this comes again, check the store in the section FileStorage", cleanup.Path);
        }
    }

    public async Task DeleteAllAsync(CancellationToken cancelToken)
    {
        foreach (var cleanup in await db.FileCleanups.AsNoTracking().OrderBy(c => c.CreatedAt).ToListAsync(cancelToken))
        {
            cancelToken.ThrowIfCancellationRequested();
            await DeleteAsync(cleanup);
        }
    }
}
