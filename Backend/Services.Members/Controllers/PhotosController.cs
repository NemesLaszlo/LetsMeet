using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Models.Photos.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Members.Controllers;

/// <summary>The photos of the members.</summary>
[ApiController]
[Route("api/photos")]
[Authorize(nameof(Permission.Public))]
public class PhotosController : ControllerBase
{
    /// <summary>Adds a photo to one's own page. The first one becomes the main photo.</summary>
    /// <remarks>
    /// The three numbers choose the square to keep, in pixels of the upright picture: its distance from the left and from the top, and the length
    /// of its sides, at least 200. Without them it is the largest square in the middle.
    /// Errors: PhotoTooLarge, TooManyPhotos, PhotoNotAPicture, PhotoTooManyPixels, PhotoCropInvalid, ServerBusy.
    /// </remarks>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<PhotoDTO>(StatusCodes.Status201Created)]
    public Task<ActionResult<PhotoDTO>> Upload([FromForm] UploadPhotoDTO photo, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Makes one of one's own photos the main one.</summary>
    /// <remarks>Errors: PhotoNotFound.</remarks>
    [HttpPut("{id:guid}/main")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> SetMain(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Deletes one of one's own photos. Moderators can delete every photo.</summary>
    /// <remarks>Errors: PhotoNotFound.</remarks>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>The picture itself, small or large.</summary>
    /// <remarks>Errors: PhotoNotFound.</remarks>
    [HttpGet("{id:guid}/{size}")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public Task<IActionResult> GetFile(Guid id, PhotoSize size, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
