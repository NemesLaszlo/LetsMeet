namespace LetsMeet.Common.Settings;

/// <summary>How much of a list one answer holds.</summary>
public static class PageLimits
{
    public const int DefaultCount = 20;

    public const int MaxCount = 50;

    /// <summary>The length of a cursor. It is a time and an id, so a longer one is none of ours.</summary>
    public const int CursorLength = 100;
}
