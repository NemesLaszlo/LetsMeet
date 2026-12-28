using LetsMeet.Services.Members.Models.Photos;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>Deletes the folders that nobody needs any more.</summary>
public interface IFileCleaner
{
    /// <summary>
    /// Deletes a folder and then its row. Call it after the commit that has stored the row. It never fails: what is left is deleted by the job.
    /// </summary>
    /// <remarks>It cannot be stopped, because the browser that asked for it may be gone already.</remarks>
    Task DeleteAsync(FileCleanup cleanup);

    /// <summary>Deletes the folders of all rows that are left.</summary>
    Task DeleteAllAsync(CancellationToken cancelToken);
}
