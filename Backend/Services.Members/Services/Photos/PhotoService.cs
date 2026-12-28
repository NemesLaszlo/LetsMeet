using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Services.Pictures;
using LetsMeet.Common.Services.Saving;
using LetsMeet.Common.Settings;
using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Models.Photos.DTOs;
using LetsMeet.Services.Members.Services.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Members.Services.Photos;

internal sealed class PhotoService(IMembersDbContext db, IMemberVisibility members, IAccountQuery accounts, IPictureProcessor pictures, IFileStore files,
    IPhotoRemoval removal, IFileCleaner cleaner, IOptionsMonitor<PhotoSettings> settings, TimeProvider time, ILogger<PhotoService> log) : IPhotoService
{
    public async Task CheckRoomAsync(Guid memberId, CancellationToken cancelToken)
    {
        var count = await db.Photos.CountAsync(p => p.MemberId == memberId, cancelToken);
        if (count >= settings.CurrentValue.MaxPhotosPerMember)
            throw Errors.TooManyPhotos();
    }

    public async Task<PhotoDTO> UploadAsync(Guid memberId, UploadPhotoDTO input, CancellationToken cancelToken)
    {
        if (input.File.Length > settings.CurrentValue.GetMaxUploadBytes())
            throw Errors.PhotoTooLarge();

        // 1. Paint the picture anew, in both sizes.
        await using var content = input.File.OpenReadStream();
        var picture = await pictures.ProcessAsync(content, cropOf(input), cancelToken);

        // 2. Save the files, and then the row: a row without its files would be a broken picture.
        var photo = new Photo { MemberId = memberId, Width = picture.Width, Height = picture.Height, CreatedAt = time.GetUtcNow().UtcDateTime };
        try
        {
            await saveAsync(photo, PhotoSize.Full, picture.Full, cancelToken);
            await saveAsync(photo, PhotoSize.Thumb, picture.Thumb, cancelToken);
            var isMain = await accounts.SaveForAsync(memberId, () => db.RunDespiteDeadlocksAsync(() => storeAsync(photo, cancelToken)), cancelToken);
            return new PhotoDTO { Id = photo.Id, IsMain = isMain, Width = photo.Width, Height = photo.Height, CreatedAt = photo.CreatedAt };
        }
        catch (Exception)
        {
            await dropFilesAsync(photo);
            throw;
        }
    }

    public async Task SetMainAsync(Guid id, Guid memberId, CancellationToken cancelToken)
    {
        // Until the commit nobody deletes the photo. The row is there, because the first upload makes it.
        await using var transaction = await db.BeginAsync(cancelToken);
        await db.LockPhotosAsync(memberId, cancelToken);

        if (!await db.Photos.AnyAsync(p => p.Id == id && p.MemberId == memberId, cancelToken))
            throw Errors.PhotoNotFound();

        await db.Members.Where(m => m.Id == memberId).ExecuteUpdateAsync(m => m.SetProperty(x => x.MainPhotoId, id), cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    public async Task DeleteAsync(Guid id, Guid memberId, bool isModerator, CancellationToken cancelToken)
    {
        // The owner of a photo never changes, so this needs no lock.
        if (!isModerator && !await db.Photos.AnyAsync(p => p.Id == id && p.MemberId == memberId, cancelToken))
            throw Errors.PhotoNotFound();

        var cleanup = await removal.RemoveAsync(id, cancelToken);
        if (cleanup == null)
            throw Errors.PhotoNotFound();

        await cleaner.DeleteAsync(cleanup);
    }

    public async Task<string> GetKeyAsync(Guid id, PhotoSize size, CancellationToken cancelToken)
    {
        var ownerId = await db.Photos.Where(p => p.Id == id).Join(members.VisibleMembers, p => p.MemberId, m => m.Id, (p, m) => (Guid?)m.Id)
            .SingleOrDefaultAsync(cancelToken);
        if (ownerId == null)
            throw Errors.PhotoNotFound();

        return PhotoFiles.KeyOf(ownerId.Value, id, size);
    }

    private static PictureCrop? cropOf(UploadPhotoDTO input)
    {
        if (input.CropX == null && input.CropY == null && input.CropSize == null)
            return null;

        // With one number missing, the square would be another one than somebody has chosen.
        if (input.CropX == null || input.CropY == null || input.CropSize == null)
            throw Errors.PhotoCropInvalid();

        return new PictureCrop(input.CropX.Value, input.CropY.Value, input.CropSize.Value);
    }

    private Task<string> saveAsync(Photo photo, PhotoSize size, byte[] picture, CancellationToken cancelToken) =>
        files.SaveAsync(PhotoFiles.FolderOf(photo.MemberId, photo.Id), PhotoFiles.NameOf(size), new MemoryStream(picture), cancelToken);

    /// <returns>Whether it is the main photo now, because there was none.</returns>
    private async Task<bool> storeAsync(Photo photo, CancellationToken cancelToken)
    {
        await db.AddRowAsync(photo.MemberId, cancelToken);

        await using var transaction = await db.BeginAsync(cancelToken);
        await db.LockPhotosAsync(photo.MemberId, cancelToken);

        // Again, because others can have come since the check before the upload.
        await CheckRoomAsync(photo.MemberId, cancelToken);

        db.Photos.Add(photo);
        await db.SaveChangesAsync(cancelToken);
        var changed = await db.Members.Where(m => m.Id == photo.MemberId && m.MainPhotoId == null)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.MainPhotoId, photo.Id), cancelToken);

        await transaction.CommitAsync(cancelToken);
        return changed > 0;
    }

    // As with a photo that is deleted: what the file store does not do now, the job does later.
    private async Task dropFilesAsync(Photo photo)
    {
        db.Photos.Entry(photo).State = EntityState.Detached;
        var cleanup = new FileCleanup { Path = PhotoFiles.FolderOf(photo.MemberId, photo.Id), CreatedAt = photo.CreatedAt };
        try
        {
            // The database can have stored it although its answer got lost, and then the files are needed.
            if (await db.Photos.AnyAsync(p => p.Id == photo.Id, CancellationToken.None))
                return;

            db.FileCleanups.Add(cleanup);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The upload of a photo failed, and the database does not answer. Nobody can see its files, but they take space. When there "
                + "is no photo with the id at the end of {Folder}, delete this folder in the file store", cleanup.Path);
            return;
        }

        await cleaner.DeleteAsync(cleanup);
    }
}
