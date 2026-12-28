using LetsMeet.Services.Members.Models.Photos;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>Deletes photos, whoever has decided it: the owner or a moderator.</summary>
public interface IPhotoRemoval
{
    /// <summary>
    /// Deletes a photo from the database. If it was the main one, the newest other one takes its place. When the context has a transaction it
    /// works in that one, otherwise in one of its own.
    /// </summary>
    /// <param name="id">The photo.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <returns>
    /// What to give to <see cref="IFileCleaner.DeleteAsync"/> after the commit. Null when there is no such photo any more.
    /// </returns>
    Task<FileCleanup?> RemoveAsync(Guid id, CancellationToken cancelToken);
}
