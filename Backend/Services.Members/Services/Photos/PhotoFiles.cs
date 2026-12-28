using LetsMeet.Services.Members.Models.Photos;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>Where the files of the photos are in the file store.</summary>
internal static class PhotoFiles
{
    /// <summary>What the picture step makes of every photo.</summary>
    public const string ContentType = "image/webp";

    /// <summary>The folder of one photo, inside the folder with all photos of the member.</summary>
    public static string FolderOf(Guid memberId, Guid photoId) => $"photos/{memberId}/{photoId}";

    public static string NameOf(PhotoSize size) => size == PhotoSize.Full ? "full.webp" : "thumb.webp";

    public static string KeyOf(Guid memberId, Guid photoId, PhotoSize size) => $"{FolderOf(memberId, photoId)}/{NameOf(size)}";
}
