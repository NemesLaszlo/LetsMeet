using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>
/// Lets one request at a time change the photos of a member, on all servers. So the number of photos stays below its limit, and there is a
/// main photo whenever there is a photo.
/// </summary>
internal static class PhotoLock
{
    /// <summary>Holds the row of a member until the transaction ends. Call it before anything else that is about the member.</summary>
    /// <remarks>It is an update that changes nothing, because that is the only lock that all four engines have.</remarks>
    public static Task LockPhotosAsync(this IMembersDbContext db, Guid memberId, CancellationToken cancelToken) =>
        db.Members.Where(m => m.Id == memberId).ExecuteUpdateAsync(m => m.SetProperty(x => x.MainPhotoId, x => x.MainPhotoId), cancelToken);
}
