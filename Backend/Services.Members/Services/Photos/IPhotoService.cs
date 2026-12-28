using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Models.Photos.DTOs;

namespace LetsMeet.Services.Members.Services.Photos;

public interface IPhotoService
{
    /// <summary>Throws when the member has as many photos as there can be.</summary>
    Task CheckRoomAsync(Guid memberId, CancellationToken cancelToken);

    /// <summary>Stores a new photo. The first one of a member becomes the main photo.</summary>
    Task<PhotoDTO> UploadAsync(Guid memberId, UploadPhotoDTO input, CancellationToken cancelToken);

    /// <summary>Makes one of the member's own photos the main one.</summary>
    Task SetMainAsync(Guid id, Guid memberId, CancellationToken cancelToken);

    /// <summary>Deletes a photo. For everybody but its owner and the moderators there is none.</summary>
    Task DeleteAsync(Guid id, Guid memberId, bool isModerator, CancellationToken cancelToken);

    /// <summary>The key of a picture in the file store, when its member is visible.</summary>
    Task<string> GetKeyAsync(Guid id, PhotoSize size, CancellationToken cancelToken);
}
