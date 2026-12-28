namespace LetsMeet.Common.Services.Pictures;

/// <summary>
/// Turns a file that somebody sent into the pictures that are stored. Nothing is stored that did not go through here: the result is drawn
/// anew, so it holds no place, no camera and nothing that hides in a file.
/// </summary>
public interface IPictureProcessor
{
    /// <param name="content">A JPEG, PNG or WebP file. Its content decides, not its name.</param>
    /// <param name="crop">The square to keep. Null: the largest one in the middle.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <exception cref="CommonLibraries.AppException">
    /// <see cref="ErrorCode.PhotoNotAPicture"/>, <see cref="ErrorCode.PhotoTooManyPixels"/>, <see cref="ErrorCode.PhotoCropInvalid"/>, or
    /// <see cref="ErrorCode.ServerBusy"/> when too many others are waiting.
    /// </exception>
    Task<ProcessedPicture> ProcessAsync(Stream content, PictureCrop? crop, CancellationToken cancelToken);
}
