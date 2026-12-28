using LetsMeet.Services.Members.Models.Members;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Members;

internal static class MemberRow
{
    /// <summary>
    /// Makes the row of a member unless it is there. It has nothing but the defaults, which means the same as no row, so it does no harm
    /// when the request ends right after it. Not inside a transaction, because an insert that fails ends that one.
    /// </summary>
    /// <exception cref="DbUpdateException">There is no such account.</exception>
    public static async Task AddRowAsync(this IMembersDbContext db, Guid id, CancellationToken cancelToken)
    {
        if (await existsAsync())
            return;
        var row = db.Members.Add(new Member { Id = id });
        try
        {
            await db.SaveChangesAsync(cancelToken);
        }
        catch (DbUpdateException)
        {
            // Otherwise the next save would try it again.
            row.State = EntityState.Detached;
            // Another request of the same member can have made it a moment ago.
            if (!await existsAsync())
                throw;
        }

        Task<bool> existsAsync() => db.Members.AnyAsync(m => m.Id == id, cancelToken);
    }
}
