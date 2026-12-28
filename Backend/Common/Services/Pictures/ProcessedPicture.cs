namespace LetsMeet.Common.Services.Pictures;

/// <summary>The files of a picture, both in the format WebP.</summary>
/// <param name="Full">The picture for its page.</param>
/// <param name="Thumb">The small one for lists.</param>
/// <param name="Width">The width of <paramref name="Full"/> in pixels.</param>
/// <param name="Height">The height of <paramref name="Full"/> in pixels.</param>
public record ProcessedPicture(byte[] Full, byte[] Thumb, int Width, int Height);
