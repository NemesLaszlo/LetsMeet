using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Common.Services.Saving;

/// <summary>For limits such as "20 reports in a day".</summary>
public static class RecentRows
{
    /// <summary>Finds out how long somebody has to wait until they may add another row.</summary>
    /// <remarks>Nothing is locked, so requests that arrive at the same moment can pass the limit by a few rows.</remarks>
    /// <param name="createdTimes">When each of their rows was created.</param>
    /// <param name="max">How many rows they may add in the period.</param>
    /// <param name="period">The period that ends now.</param>
    /// <param name="now">The current time, in UTC.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <returns>Null when they may add one now.</returns>
    public static async Task<TimeSpan?> FindWaitAsync(this IQueryable<DateTime> createdTimes, int max, TimeSpan period, DateTime now,
        CancellationToken cancelToken)
    {
        var start = now - period;

        // As soon as this row is older than the period, there is room for another one.
        var blocking = await createdTimes.Where(t => t > start)
            .OrderByDescending(t => t)
            .Skip(max - 1)
            .Select(t => (DateTime?)t)
            .FirstOrDefaultAsync(cancelToken);

        return blocking == null ? null : blocking.Value - start;
    }
}
