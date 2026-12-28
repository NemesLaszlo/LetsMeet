using System.Text;
using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Services.Pictures;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Services.Photos;
using NUnit.Framework.Constraints;
using SkiaSharp;

namespace LetsMeet.Tests.Photos;

/// <summary>What becomes of a file that somebody sends.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class PictureProcessorTests
{
    [Test]
    public async Task A_picture_comes_back_upright([Range(1, 8)] int orientation)
    {
        var result = await processAsync(TestPictures.Turned(900, 700, orientation), null);
        Assert.That(cornersOf(result.Full), Is.EqualTo(new[] { "top left", "top right", "bottom left", "bottom right" }));
        Assert.That(cornersOf(result.Thumb), Is.EqualTo(new[] { "top left", "top right", "bottom left", "bottom right" }));
    }

    [Test]
    public async Task The_square_is_measured_in_the_upright_picture([Range(1, 8)] int orientation)
    {
        // The right half has a width of 450, so this one is all in one field, and in no other when the numbers are turned.
        var result = await processAsync(TestPictures.Turned(900, 700, orientation), new PictureCrop(660, 20, 230));
        Assert.That(cornersOf(result.Full), Is.All.EqualTo("top right"));
        Assert.That((result.Width, result.Height), Is.EqualTo((230, 230)));
        // Across the line in the middle from left to right: 100 pixels of the left half and 100 of the right one.
        var middle = await processAsync(TestPictures.Turned(900, 700, orientation), new PictureCrop(350, 500, 200));
        Assert.That(cornersOf(middle.Full), Is.EqualTo(new[] { "bottom left", "bottom right", "bottom left", "bottom right" }));
    }

    [Test]
    public async Task Nothing_is_left_that_tells_about_the_place()
    {
        var photo = TestPictures.WithMetadata(700, 700);
        Assert.That(Encoding.Latin1.GetString(photo).Split(TestPictures.Secret), Has.Length.EqualTo(4), "it is in the original three times");
        var result = await processAsync(photo, null);
        foreach (var file in new[] { result.Full, result.Thumb })
        {
            Assert.That(TestPictures.PartsOf(file), Is.EqualTo(new[] { "VP8 " }), "the picture and nothing else");
            Assert.That(Encoding.Latin1.GetString(file), Does.Not.Contain(TestPictures.Secret));
        }
    }

    [Test]
    public async Task Colors_of_another_profile_look_the_same_without_it()
    {
        // The red of sRGB, in the numbers of Display P3.
        var result = await processAsync(TestPictures.InDisplayP3(300, new SKColor(234, 51, 35)), null);
        using var picture = SKBitmap.Decode(result.Full);
        Assert.That(isLike(picture.GetPixel(150, 150), new SKColor(255, 0, 0)), $"{picture.GetPixel(150, 150)}");
        Assert.That(TestPictures.PartsOf(result.Full), Has.None.EqualTo("ICCP"));
    }

    [TestCase(1000, 800, 640, 128)]
    [TestCase(300, 250, 250, 128)]
    [TestCase(100, 90, 90, 90)]
    [TestCase(1, 1, 1, 1)]
    public async Task No_picture_gets_larger_than_it_was(int width, int height, int full, int thumb)
    {
        var result = await processAsync(TestPictures.Draw(width, height), null);
        Assert.That((result.Width, result.Height), Is.EqualTo((full, full)));
        Assert.That((sizeOf(result.Full), sizeOf(result.Thumb)), Is.EqualTo(((full, full), (thumb, thumb))));
    }

    [TestCase(SKEncodedImageFormat.Jpeg)]
    [TestCase(SKEncodedImageFormat.Png)]
    [TestCase(SKEncodedImageFormat.Webp)]
    public async Task Three_formats_are_taken(SKEncodedImageFormat format) =>
        Assert.That(cornersOf((await processAsync(TestPictures.Draw(400, 400, format), null)).Full), Has.Length.EqualTo(4).And.Unique);

    [Test]
    public void What_is_no_picture_is_refused()
    {
        var gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");
        var jpeg = TestPictures.Draw(500, 500);
        using (var codec = SKCodec.Create(new SKMemoryStream(TestPictures.Animated(300))))
            Assert.That(codec.FrameCount, Is.EqualTo(2), "the test itself");
        foreach (var (name, file) in new (string, byte[])[]
        {
            ("nothing", []), ("a text", "I am a text"u8.ToArray()), ("a drawing", "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray()), ("a GIF", gif),
            ("one that moves", TestPictures.Animated(300)), ("half of one", jpeg[..(jpeg.Length / 2)])
        })
            Assert.That(() => processAsync(file, null), throws(ErrorCode.PhotoNotAPicture), name);
    }

    [TestCase(10_000, 5_000, ErrorCode.PhotoTooManyPixels)]
    [TestCase(4_001, 4_000, ErrorCode.PhotoTooManyPixels)]
    [TestCase(65_536, 65_536, ErrorCode.PhotoTooManyPixels)] // more than an int can count
    [TestCase(4_000, 4_000, ErrorCode.PhotoNotAPicture)] // as many as there can be, but there are none in the file
    public void The_header_is_enough_to_refuse_a_huge_picture(int width, int height, ErrorCode error) =>
        Assert.That(() => processAsync(TestPictures.OnlyHeader(width, height), null), throws(error));

    [TestCase(0, 0, 199)]
    [TestCase(-1, 0, 200)]
    [TestCase(0, -1, 200)]
    [TestCase(301, 0, 200)]
    [TestCase(0, 201, 200)]
    [TestCase(0, 0, 401)]
    [TestCase(int.MaxValue, 0, 200)]
    [TestCase(0, 0, int.MaxValue)]
    [TestCase(int.MinValue, int.MinValue, int.MaxValue)]
    public void A_square_that_does_not_fit_is_refused(int x, int y, int size) =>
        Assert.That(() => processAsync(TestPictures.Draw(500, 400), new PictureCrop(x, y, size)), throws(ErrorCode.PhotoCropInvalid));

    [Test]
    public async Task What_is_transparent_stays_so()
    {
        var result = await processAsync(TestPictures.Transparent(300), null);
        using var picture = SKBitmap.Decode(result.Thumb);
        Assert.That(picture.GetPixel(0, 0).Alpha, Is.Zero);
        Assert.That(isLike(picture.GetPixel(64, 64), TestPictures.TopLeft));
    }

    [Test]
    public async Task Of_five_at_once_two_are_open()
    {
        using var gate = new PictureGate { LongestWait = TimeSpan.FromMinutes(5) }; // so that a slow computer changes nothing
        using var end = new ManualResetEventSlim();
        var processor = new PictureProcessor(gate);
        var (photo, started, open, most) = (TestPictures.Noise(1000), 0, 0, 0);
        var uploads = Enumerable.Range(0, 5).Select(_ => Task.Run(async () =>
        {
            var file = new StoppedStream(photo, () =>
            {
                most = Math.Max(most, Interlocked.Increment(ref open));
                end.Wait();
                Interlocked.Decrement(ref open);
            });
            var work = processor.ProcessAsync(file, null, CancellationToken.None);
            Interlocked.Increment(ref started); // it has read the header and is in the line, or it is open
            return await work;
        })).ToArray();
        Assert.That(() => (Volatile.Read(ref started), Volatile.Read(ref open)), Is.EqualTo((5, 2)).After(60_000, 10));
        end.Set();
        Assert.That((await Task.WhenAll(uploads)).Select(u => u.Width), Is.All.EqualTo(640));
        Assert.That(most, Is.EqualTo(2));
    }

    [Test]
    public async Task Nobody_waits_forever_and_work_that_fails_leaves_its_place()
    {
        using var gate = new PictureGate { LongestWait = TimeSpan.FromMilliseconds(50) };
        using var end = new ManualResetEventSlim();
        var works = Enumerable.Range(0, PhotoLimits.AtOnce).Select(_ => gate.RunAsync<int>(() =>
        {
            end.Wait();
            throw Errors.PhotoNotAPicture();
        }, CancellationToken.None)).ToArray();
        Assert.That(() => gate.RunAsync(() => 0, CancellationToken.None), throws(ErrorCode.ServerBusy));
        end.Set();
        foreach (var work in works)
            Assert.That(() => work, throws(ErrorCode.PhotoNotAPicture));
        Assert.That(await Task.WhenAll(Enumerable.Range(0, PhotoLimits.AtOnce).Select(i => gate.RunAsync(() => i, CancellationToken.None))), Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public async Task When_too_many_wait_the_next_one_is_refused_at_once()
    {
        using var gate = new PictureGate { LongestWait = Timeout.InfiniteTimeSpan };
        using var end = new ManualResetEventSlim();
        var works = Enumerable.Range(0, PhotoLimits.AtOnce + PhotoLimits.Waiting).Select(i => gate.RunAsync(() =>
        {
            end.Wait();
            return i;
        }, CancellationToken.None)).ToArray();
        Assert.That(() => gate.RunAsync(() => 0, CancellationToken.None), throws(ErrorCode.ServerBusy));
        end.Set();
        Assert.That(await Task.WhenAll(works), Is.EqualTo(Enumerable.Range(0, works.Length)));
    }

    private static async Task<ProcessedPicture> processAsync(byte[] file, PictureCrop? crop)
    {
        using var gate = new PictureGate();
        using var content = new MemoryStream(file);
        var result = await new PictureProcessor(gate).ProcessAsync(content, crop, CancellationToken.None);
        Assert.That(content.CanRead, "the stream belongs to the caller");
        return result;
    }

    private static EqualConstraint<ErrorCode> throws(ErrorCode code) =>
        Throws.InstanceOf<AppException<ErrorCode>>().With.Property(nameof(AppException<ErrorCode>.Error)).EqualTo(code);

    private static (int, int) sizeOf(byte[] file)
    {
        using var codec = SKCodec.Create(new MemoryStream(file));
        Assert.That(codec.EncodedFormat, Is.EqualTo(SKEncodedImageFormat.Webp));
        return (codec.Info.Width, codec.Info.Height);
    }

    // Which field of the original is in each corner. A little inside, because the lines between the fields are not sharp.
    private static string[] cornersOf(byte[] file)
    {
        using var picture = SKBitmap.Decode(file);
        var (near, far) = (picture.Width / 8, picture.Width - 1 - picture.Width / 8);
        return [.. new[] { (near, near), (far, near), (near, far), (far, far) }.Select(p => nameOf(picture.GetPixel(p.Item1, p.Item2)))];
    }

    private static string nameOf(SKColor color) => new[]
    {
        ("top left", TestPictures.TopLeft), ("top right", TestPictures.TopRight), ("bottom left", TestPictures.BottomLeft), ("bottom right", TestPictures.BottomRight)
    }.Where(f => isLike(color, f.Item2)).Select(f => f.Item1).SingleOrDefault() ?? $"{color}";

    // The files are made for eyes and not for numbers.
    private static bool isLike(SKColor one, SKColor other) =>
        Math.Abs(one.Red - other.Red) + Math.Abs(one.Green - other.Green) + Math.Abs(one.Blue - other.Blue) < 60;

    /// <summary>Stops the reader once it is behind the header, so the test decides how long a picture takes.</summary>
    private sealed class StoppedStream(byte[] content, Action stop) : MemoryStream(content)
    {
        private const int Header = 100_000;

        private bool _hasStopped;

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (Position > Header && !_hasStopped)
            {
                _hasStopped = true;
                stop();
            }
            return base.Read(buffer, offset, count);
        }

        public override int Read(Span<byte> buffer)
        {
            var copy = new byte[buffer.Length];
            var count = Read(copy, 0, copy.Length);
            copy.AsSpan(0, count).CopyTo(buffer);
            return count;
        }
    }
}
