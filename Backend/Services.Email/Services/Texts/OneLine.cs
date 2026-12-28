using System.Buffers;
using System.Text;

namespace LetsMeet.Services.Email.Services.Texts;

/// <summary>Makes one harmless line of a text that somebody else wrote.</summary>
internal static class OneLine
{
    // These signs turn the direction of what follows them. A title with one could write the rest of a subject backward.
    private static readonly SearchValues<char> directionSigns = SearchValues.Create("\u202A\u202B\u202C\u202D\u202E\u2066\u2067\u2068\u2069");

    // Unicode keeps these blocks for scripts such as Arabic and Hebrew.
    private static readonly (int First, int Last)[] rightToLeftBlocks =
        [(0x0590, 0x08FF), (0xFB1D, 0xFDFF), (0xFE70, 0xFEFF), (0x10800, 0x10FFF), (0x1E800, 0x1EFFF)];

    /// <summary>The text without line breaks, control characters and signs that turn its direction, and with single spaces.</summary>
    public static string Of(string text)
    {
        var line = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (directionSigns.Contains(c))
                continue;

            if (!isGap(c))
                line.Append(c);
            else if (line.Length > 0 && line[^1] != ' ')
                line.Append(' ');
        }
        return line.ToString().TrimEnd();
    }

    /// <summary>
    /// The same as part of an English line. A title in Arabic or Hebrew runs from right to left, and would otherwise pull the signs next to it
    /// to its other side.
    /// </summary>
    public static string Inside(string text)
    {
        var line = Of(text);

        // The two signs stand only where they are needed, because an old mail program can show them as boxes.
        return line.EnumerateRunes().Any(isRightToLeft) ? $"\u2068{line}\u2069" : line;
    }

    // White space includes the two line breaks that only Unicode has. They are no control characters.
    private static bool isGap(char c) => char.IsControl(c) || char.IsWhiteSpace(c);

    private static bool isRightToLeft(Rune sign) => rightToLeftBlocks.Any(block => sign.Value >= block.First && sign.Value <= block.Last);
}
