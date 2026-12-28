using System.Globalization;
using LetsMeet.Common;

namespace LetsMeet.Services.Activities.Services;

/// <summary>
/// The place of an activity in a list: its start, and its id because several can start at the same moment. The next part of the list
/// begins behind it, whatever was added or removed in between.
/// </summary>
internal readonly record struct ActivityCursor(DateTime StartsAt, Guid Id)
{
    public static ActivityCursor Parse(string cursor)
    {
        var parts = cursor.Split('_');
        return parts.Length == 2 && Guid.TryParseExact(parts[1], "N", out var id)
            && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) && ticks <= DateTime.MaxValue.Ticks
            ? new(new DateTime(ticks, DateTimeKind.Utc), id)
            : throw Errors.InvalidInput("The cursor is none of this list.");
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{StartsAt.Ticks}_{Id:N}");
}
