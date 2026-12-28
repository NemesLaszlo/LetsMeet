using Microsoft.AspNetCore.Http;

namespace LetsMeet.Services.Members.Models.Photos.DTOs;

/// <summary>
/// A new photo. The three numbers choose the square to keep, in pixels of the upright picture. Without them it is the largest square in the
/// middle.
/// </summary>
public class UploadPhotoDTO
{
    /// <summary>A JPEG, PNG or WebP picture.</summary>
    public required IFormFile File { get; init; }

    /// <summary>The distance of the square from the left.</summary>
    public int? CropX { get; init; }

    /// <summary>The distance of the square from the top.</summary>
    public int? CropY { get; init; }

    /// <summary>The length of its sides, at least 200.</summary>
    public int? CropSize { get; init; }
}
