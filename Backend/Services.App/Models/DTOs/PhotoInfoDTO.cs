namespace LetsMeet.Services.App.Models.DTOs;

/// <summary>What members can upload, so that a page can refuse a file before it is sent.</summary>
public class PhotoInfoDTO
{
    /// <summary>The size of one file.</summary>
    public required long MaxUploadBytes { get; init; }

    /// <summary>For one member.</summary>
    public required int MaxPhotos { get; init; }
}
