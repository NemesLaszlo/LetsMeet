using LetsMeet.Common.Authorization;
using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Services.Members.Filters;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Models.Photos.DTOs;
using LetsMeet.Services.Members.Services.Photos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Members.Controllers;

/// <summary>The photos of the members.</summary>
[ApiController]
[Route("api/photos")]
[Authorize(nameof(Permission.Public))]
public class PhotosController(IPhotoService photos, IFileStore files, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>Adds a photo to one's own page. The first one becomes the main photo.</summary>
    /// <remarks>
    /// The three numbers choose the square to keep, in pixels of the upright picture: its distance from the left and from the top, and the length
    /// of its sides, at least 200. Without them it is the largest square in the middle.
    /// Errors: PhotoTooLarge, TooManyPhotos, PhotoNotAPicture, PhotoTooManyPixels, PhotoCropInvalid, ServerBusy,
    /// FileStoreUnavailable.
    /// </remarks>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ServiceFilter<PhotoUploadFilter>]
    [ProducesResponseType<PhotoDTO>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PhotoDTO>> Upload([FromForm] UploadPhotoDTO photo, CancellationToken cancelToken) =>
        StatusCode(StatusCodes.Status201Created, await photos.UploadAsync(User.GetAccountId(), photo, cancelToken));

    /// <summary>Makes one of one's own photos the main one.</summary>
    /// <remarks>Errors: PhotoNotFound.</remarks>
    [HttpPut("{id:guid}/main")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetMain(Guid id, CancellationToken cancelToken)
    {
        await photos.SetMainAsync(id, User.GetAccountId(), cancelToken);
        return NoContent();
    }

    /// <summary>Deletes one of one's own photos. Moderators can delete every photo.</summary>
    /// <remarks>Errors: PhotoNotFound.</remarks>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancelToken)
    {
        var isModerator = (await authorization.AuthorizeAsync(User, nameof(Permission.Moderator))).Succeeded;
        await photos.DeleteAsync(id, User.GetAccountId(), isModerator, cancelToken);
        return NoContent();
    }

    /// <summary>The picture itself, small or large.</summary>
    /// <remarks>Errors: PhotoNotFound, FileStoreUnavailable.</remarks>
    [HttpGet("{id:guid}/{size}")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> GetFile(Guid id, PhotoSize size, CancellationToken cancelToken) =>
        await this.SendFileAsync(files, await photos.GetKeyAsync(id, size, cancelToken), PhotoFiles.ContentType, cancelToken);
}
