using System.Diagnostics.CodeAnalysis;
using LetsMeet.Common;
using LetsMeet.Common.Services.Pictures;
using LetsMeet.Common.Settings;
using SkiaSharp;

namespace LetsMeet.Services.Members.Services.Photos;

internal sealed class PictureProcessor(PictureGate gate) : IPictureProcessor
{
    private static readonly SKColorSpace srgb = SKColorSpace.CreateSrgb();

    // With the steps in between: a picture that shrinks to a tenth would otherwise flicker at fine lines.
    private static readonly SKSamplingOptions smooth = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public async Task<ProcessedPicture> ProcessAsync(Stream content, PictureCrop? crop, CancellationToken cancelToken)
    {
        // Only the beginning of the file. A small file can hold a picture that fills the memory, so its size is known before it is opened.
        using var stream = new SKManagedStream(content, disposeManagedStream: false);
        using var codec = SKCodec.Create(stream);

        if (!isStillPicture(codec))
            throw Errors.PhotoNotAPicture();

        if ((long)codec.Info.Width * codec.Info.Height > PhotoLimits.MaxPixels)
            throw Errors.PhotoTooManyPixels();

        var square = squareOf(Upright.SizeOf(codec.EncodedOrigin, codec.Info.Size), crop);
        return await gate.RunAsync(() => convert(codec, square, cancelToken), cancelToken);
    }

    // A file with several frames moves, and only the first one would be left of it.
    private static bool isStillPicture([NotNullWhen(true)] SKCodec? codec)
    {
        if (codec == null || codec.FrameCount > 1)
            return false;

        return codec.EncodedFormat is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp;
    }

    private static PictureCrop squareOf(SKSizeI picture, PictureCrop? crop)
    {
        if (crop == null)
        {
            var size = Math.Min(picture.Width, picture.Height);
            return new PictureCrop((picture.Width - size) / 2, (picture.Height - size) / 2, size);
        }

        if (crop.Size < PhotoLimits.MinCropSize || crop.X < 0 || crop.Y < 0)
            throw Errors.PhotoCropInvalid();

        // The size is subtracted and not added, because the sum of two large numbers can be negative.
        if (crop.X > picture.Width - crop.Size || crop.Y > picture.Height - crop.Size)
            throw Errors.PhotoCropInvalid();

        return crop;
    }

    private static ProcessedPicture convert(SKCodec codec, PictureCrop square, CancellationToken cancelToken)
    {
        var info = codec.Info.WithColorType(SKColorType.Rgba8888).WithColorSpace(srgb);
        if (info.AlphaType != SKAlphaType.Opaque)
            info = info.WithAlphaType(SKAlphaType.Premul);

        using var pixels = new SKBitmap(info);

        // Also a file that ends too early is refused. Its lower part would be gray.
        if (codec.GetPixels(info, pixels.GetPixels()) != SKCodecResult.Success)
            throw Errors.PhotoNotAPicture();

        // The image can then use them without a copy.
        pixels.SetImmutable();
        using var image = SKImage.FromBitmap(pixels);
        cancelToken.ThrowIfCancellationRequested();

        var turn = Upright.Turn(codec.EncodedOrigin, codec.Info.Size);
        var side = Math.Min(square.Size, PhotoLimits.FullSize);
        var full = paint(image, turn, square, side);
        var thumb = paint(image, turn, square, Math.Min(square.Size, PhotoLimits.ThumbSize));
        return new(full, thumb, side, side);
    }

    private static byte[] paint(SKImage image, SKMatrix turn, PictureCrop square, int side)
    {
        // Without a color space the file gets no color profile, and every browser takes that for sRGB, which the pixels are.
        using var surface = SKSurface.Create(new SKImageInfo(side, side, SKColorType.Rgba8888, image.AlphaType))
            ?? throw new InvalidOperationException($"There is no room for a picture of {side} x {side} pixels.");
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Scale(side / (float)square.Size);
        surface.Canvas.Translate(-square.X, -square.Y);
        surface.Canvas.Concat(turn);
        surface.Canvas.DrawImage(image, 0, 0, smooth);

        using var painted = surface.PeekPixels();
        using var file = painted.Encode(new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossy, PhotoLimits.Quality))
            ?? throw new InvalidOperationException($"A picture of {side} x {side} pixels could not be written as WebP.");
        return file.ToArray();
    }
}
