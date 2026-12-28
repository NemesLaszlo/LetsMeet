using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace LetsMeet.Tests.Photos;

/// <summary>Pictures that the tests draw themselves: four fields of color, so that one can see how a picture lies.</summary>
internal static class TestPictures
{
    /// <summary>Stands in the metadata of <see cref="WithMetadata"/>. It must not be in anything that is stored.</summary>
    public const string Secret = "47.4979 19.0402 at home";

    public static readonly SKColor TopLeft = new(220, 30, 30);
    public static readonly SKColor TopRight = new(30, 200, 30);
    public static readonly SKColor BottomLeft = new(30, 30, 220);
    public static readonly SKColor BottomRight = new(230, 220, 30);

    public static byte[] Draw(int width, int height, SKEncodedImageFormat format = SKEncodedImageFormat.Jpeg) => encode(width, height, (x, y) => (x, y), format);

    /// <summary>
    /// The file of a camera that was held in another way: the pixels lie as the sensor saw them, and the EXIF data says how to turn them.
    /// </summary>
    /// <param name="width">The width of the picture when it stands upright.</param>
    /// <param name="height">Its height.</param>
    /// <param name="orientation">The number in the EXIF data, from 1 to 8.</param>
    public static byte[] Turned(int width, int height, int orientation)
    {
        // As the standard defines it: which sides of the picture the first row and the first column of the file are.
        Func<int, int, (int X, int Y)> placeOf = orientation switch
        {
            1 => (column, row) => (column, row),
            2 => (column, row) => (width - 1 - column, row),
            3 => (column, row) => (width - 1 - column, height - 1 - row),
            4 => (column, row) => (column, height - 1 - row),
            5 => (column, row) => (row, column),
            6 => (column, row) => (width - 1 - row, column),
            7 => (column, row) => (width - 1 - row, height - 1 - column),
            8 => (column, row) => (row, height - 1 - column),
            _ => throw new ArgumentOutOfRangeException(nameof(orientation))
        };
        var isTurned = orientation > 4;
        var jpeg = encode(isTurned ? height : width, isTurned ? width : height, placeOf, SKEncodedImageFormat.Jpeg, (width, height));
        return withSegment(jpeg, 0xE1, exif(orientation));
    }

    /// <summary>A photo that tells where it was taken: in its EXIF data, in XMP and in a comment.</summary>
    public static byte[] WithMetadata(int width, int height)
    {
        var jpeg = withSegment(Draw(width, height), 0xE1, exif(1));
        jpeg = withSegment(jpeg, 0xE1, Encoding.ASCII.GetBytes($"http://ns.adobe.com/xap/1.0/\0<x:xmpmeta xmlns:x=\"adobe:ns:meta/\">{Secret}</x:xmpmeta>"));
        return withSegment(jpeg, 0xFE, Encoding.ASCII.GetBytes(Secret));
    }

    /// <summary>One color, as numbers in the color space of newer phones, with the profile that says so.</summary>
    public static byte[] InDisplayP3(int size, SKColor numbers)
    {
        using var colors = SKColorSpace.CreateRgb(SKColorSpaceTransferFn.Srgb, SKColorSpaceXyz.DisplayP3);
        using var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Opaque, colors));
        var pixels = bitmap.GetPixelSpan();
        for (var i = 0; i < pixels.Length; i += 4)
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (numbers.Red, numbers.Green, numbers.Blue, 255);
        using var file = bitmap.PeekPixels().Encode(SKEncodedImageFormat.Png, 100);
        return file!.ToArray();
    }

    /// <summary>A file that says how large it is and then ends.</summary>
    public static byte[] OnlyHeader(int width, int height)
    {
        var chunk = new byte[17];
        "IHDR"u8.CopyTo(chunk);
        BinaryPrimitives.WriteInt32BigEndian(chunk.AsSpan(4), width);
        BinaryPrimitives.WriteInt32BigEndian(chunk.AsSpan(8), height);
        (chunk[12], chunk[13]) = (8, 2); // 8 bits for each of the three colors
        var (length, check) = (new byte[4], new byte[4]);
        BinaryPrimitives.WriteInt32BigEndian(length, 13);
        BinaryPrimitives.WriteUInt32BigEndian(check, checksum(chunk));
        // The start of the pixels, because a reader looks for them before it says anything.
        return [0x89, .. "PNG\r\n"u8, 0x1A, (byte)'\n', .. length, .. chunk, .. check, 0, 0, 1, 0, .. "IDAT"u8];
    }

    /// <summary>A field of <see cref="TopLeft"/> in the middle and nothing around it.</summary>
    public static byte[] Transparent(int size)
    {
        using var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
        bitmap.Erase(SKColors.Transparent);
        bitmap.Erase(TopLeft, new SKRectI(size / 4, size / 4, size * 3 / 4, size * 3 / 4));
        using var file = bitmap.PeekPixels().Encode(SKEncodedImageFormat.Png, 100);
        return file!.ToArray();
    }

    public static byte[] Animated(int size)
    {
        // Two that differ. Of two equal ones, the encoder keeps one.
        using var one = SKBitmap.Decode(Draw(size, size));
        using var other = SKBitmap.Decode(Transparent(size));
        var time = TimeSpan.FromMilliseconds(100);
        using var file = SKWebpEncoder.EncodeAnimated([new(one, time), new(other, time)], SKWebpEncoderOptions.Default);
        return file!.ToArray();
    }

    /// <summary>A large file, because noise cannot be compressed.</summary>
    public static byte[] Noise(int size)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Opaque));
        new Random(1).NextBytes(bitmap.GetPixelSpan());
        using var file = bitmap.PeekPixels().Encode(SKEncodedImageFormat.Jpeg, 95);
        return file!.ToArray();
    }

    /// <summary>The kinds of data in a WebP file, such as <c>VP8 </c> for the picture and <c>EXIF</c>.</summary>
    public static string[] PartsOf(byte[] webp)
    {
        var parts = new List<string>();
        for (var at = 12; at + 8 <= webp.Length;)
        {
            parts.Add(Encoding.ASCII.GetString(webp, at, 4));
            var length = BinaryPrimitives.ReadInt32LittleEndian(webp.AsSpan(at + 4));
            at += 8 + length + length % 2;
        }
        return [.. parts];
    }

    private static byte[] encode(int width, int height, Func<int, int, (int X, int Y)> placeOf, SKEncodedImageFormat format, (int Width, int Height)? upright = null)
    {
        var (fullWidth, fullHeight) = upright ?? (width, height);
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        var pixels = bitmap.GetPixelSpan();
        for (var row = 0; row < height; row++)
            for (var column = 0; column < width; column++)
            {
                var (x, y) = placeOf(column, row);
                var color = (x < fullWidth / 2, y < fullHeight / 2) switch
                {
                    (true, true) => TopLeft,
                    (false, true) => TopRight,
                    (true, false) => BottomLeft,
                    _ => BottomRight
                };
                var at = (row * width + column) * 4;
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (color.Red, color.Green, color.Blue, 255);
            }
        using var file = bitmap.PeekPixels().Encode(format, 95);
        return file!.ToArray();
    }

    // The CRC-32 that PNG asks for.
    private static uint checksum(byte[] content)
    {
        var sum = uint.MaxValue;
        foreach (var part in content)
        {
            sum ^= part;
            for (var bit = 0; bit < 8; bit++)
                sum = (sum & 1) == 1 ? sum >> 1 ^ 0xEDB88320 : sum >> 1;
        }
        return ~sum;
    }

    // Two entries: how to turn the picture, and a text about the place.
    private static byte[] exif(int orientation)
    {
        var text = Encoding.ASCII.GetBytes(Secret + "\0");
        using var tiff = new MemoryStream();
        using (var writer = new BinaryWriter(tiff, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("II"u8);
            writer.Write((ushort)42);
            writer.Write(8); // where the entries begin
            writer.Write((ushort)2);
            writeEntry(0x010E, 2, text.Length, 8 + 2 + 2 * 12 + 4); // ImageDescription, behind the entries
            writeEntry(0x0112, 3, 1, orientation);
            writer.Write(0); // no more entries
            writer.Write(text);

            void writeEntry(ushort tag, ushort type, int count, int value)
            {
                writer.Write(tag);
                writer.Write(type);
                writer.Write(count);
                writer.Write(value);
            }
        }
        return [.. "Exif\0\0"u8, .. tiff.ToArray()];
    }

    // Right behind the two bytes with which every JPEG begins.
    private static byte[] withSegment(byte[] jpeg, byte marker, byte[] content)
    {
        var length = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)(content.Length + 2));
        return [.. jpeg[..2], 0xFF, marker, .. length, .. content, .. jpeg[2..]];
    }
}
