namespace LetsMeet.Services.Members.Models.Photos.DTOs;

/// <summary>A photo of a member. The pictures are at <c>/api/photos/{id}/thumb</c> and <c>/api/photos/{id}/full</c>.</summary>
public class PhotoDTO
{
    public required Guid Id { get; init; }

    /// <summary>Whether lists show this one.</summary>
    public required bool IsMain { get; init; }

    /// <summary>The width of the large picture in pixels.</summary>
    public required int Width { get; init; }

    /// <summary>The height of the large picture in pixels.</summary>
    public required int Height { get; init; }

    public required DateTime CreatedAt { get; init; }
}
