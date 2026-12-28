using SkiaSharp;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>Cameras store a picture as the sensor saw it, and write next to it how it has to be turned.</summary>
internal static class Upright
{
    /// <summary>The size of the picture after the turn.</summary>
    /// <param name="origin">Where the first pixel of the file belongs, and in which direction the lines go.</param>
    /// <param name="file">The size in the file.</param>
    /// <remarks>In the last four, the lines of the file are the columns of the picture.</remarks>
    public static SKSizeI SizeOf(SKEncodedOrigin origin, SKSizeI file) =>
        origin >= SKEncodedOrigin.LeftTop ? new(file.Height, file.Width) : file;

    /// <summary>How to paint the picture so that it stands upright.</summary>
    public static SKMatrix Turn(SKEncodedOrigin origin, SKSizeI file)
    {
        var size = SizeOf(origin, file);
        var (w, h) = (size.Width, size.Height);
        return origin switch
        {
            SKEncodedOrigin.TopRight => matrix(-1, 0, w, 0, 1, 0),
            SKEncodedOrigin.BottomRight => matrix(-1, 0, w, 0, -1, h),
            SKEncodedOrigin.BottomLeft => matrix(1, 0, 0, 0, -1, h),
            SKEncodedOrigin.LeftTop => matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => matrix(0, -1, w, 1, 0, 0),
            SKEncodedOrigin.RightBottom => matrix(0, -1, w, -1, 0, h),
            SKEncodedOrigin.LeftBottom => matrix(0, 1, 0, -1, 0, h),
            _ => SKMatrix.Identity
        };
    }

    // The new x is a * x + b * y + c, the new y is d * x + e * y + f.
    private static SKMatrix matrix(float a, float b, float c, float d, float e, float f) => new(a, b, c, d, e, f, 0, 0, 1);
}
