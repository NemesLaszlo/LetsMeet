namespace LetsMeet.Common.Services.Pictures;

/// <summary>A square in a picture that stands upright, in its pixels.</summary>
/// <param name="X">The distance from the left.</param>
/// <param name="Y">The distance from the top.</param>
/// <param name="Size">The length of a side.</param>
public record PictureCrop(int X, int Y, int Size);
