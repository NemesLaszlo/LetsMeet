namespace LetsMeet.Common.Settings;

/// <summary>The fixed limits of photos. What an administrator can change is in <see cref="PhotoSettings"/>.</summary>
public static class PhotoLimits
{
    /// <summary>A small file can unpack to a huge picture. One of 16 million pixels takes 64 MB of memory.</summary>
    public const int MaxPixels = 16_000_000;

    /// <summary>The side of the large picture in pixels. A smaller original stays as it is.</summary>
    public const int FullSize = 640;

    /// <summary>The side of the picture for lists in pixels.</summary>
    public const int ThumbSize = 128;

    /// <summary>The smallest square that can be cut out, in pixels.</summary>
    public const int MinCropSize = 200;

    /// <summary>The quality of the WebP files, from 0 to 100.</summary>
    public const int Quality = 80;

    /// <summary>How many pictures a server unpacks at once.</summary>
    public const int AtOnce = 2;

    /// <summary>How many more can wait for their turn. The next one gets the answer <see cref="ErrorCode.ServerBusy"/> at once.</summary>
    public const int Waiting = 6;

    /// <summary>How long one waits. After that the answer is <see cref="ErrorCode.ServerBusy"/> too.</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);
}
