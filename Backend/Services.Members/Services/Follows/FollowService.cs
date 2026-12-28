using System.Linq.Expressions;
using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Services.Members.Models.Follows.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Follows;

internal sealed class FollowService(IMembersDbContext db, IMemberVisibility members, IAccountQuery accounts, TimeProvider time) : IFollowService
{
    private const int MaxAttempts = 3;

    public Task<PaginationDTO<FollowedMemberDTO>> ListFollowersAsync(Guid memberId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken) =>
        listAsync(memberId, f => f.FollowedId == memberId, f => f.FollowerId, readerId, query, cancelToken);

    public Task<PaginationDTO<FollowedMemberDTO>> ListFollowingAsync(Guid memberId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken) =>
        listAsync(memberId, f => f.FollowerId == memberId, f => f.FollowedId, readerId, query, cancelToken);

    public async Task FollowAsync(Guid memberId, Guid readerId, CancellationToken cancelToken)
    {
        await checkAsync(memberId, readerId, cancelToken);
        if (!await followsAsync(memberId, readerId, cancelToken))
            await accounts.SaveForAsync(readerId, () => addAsync(memberId, readerId, cancelToken), cancelToken);
    }

    public async Task UnfollowAsync(Guid memberId, Guid readerId, CancellationToken cancelToken)
    {
        await checkAsync(memberId, readerId, cancelToken);
        await db.Follows.Where(f => f.FollowerId == readerId && f.FollowedId == memberId).ExecuteDeleteAsync(cancelToken);
    }

    private async Task addAsync(Guid memberId, Guid readerId, CancellationToken cancelToken)
    {
        db.Follows.Add(new Follow { FollowerId = readerId, FollowedId = memberId, CreatedAt = time.GetUtcNow().UtcDateTime });
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.SaveChangesAsync(cancelToken);
                return;
            }
            catch (DbUpdateException)
            {
                if (await followsAsync(memberId, readerId, cancelToken))
                    return; // another request of the reader was faster
                await checkVisibleAsync(memberId, cancelToken); // the account of the member can be gone since the first check
                // Still here: whoever clicks quickly has already taken the row away again that was in the way.
                if (attempt == MaxAttempts)
                    throw;
            }
        }
    }

    private Task checkAsync(Guid memberId, Guid readerId, CancellationToken cancelToken) =>
        memberId == readerId ? throw Errors.CannotFollowSelf() : checkVisibleAsync(memberId, cancelToken);

    private async Task checkVisibleAsync(Guid memberId, CancellationToken cancelToken)
    {
        if (!await members.VisibleMembers.AnyAsync(m => m.Id == memberId, cancelToken))
            throw Errors.MemberNotFound();
    }

    private Task<bool> followsAsync(Guid memberId, Guid readerId, CancellationToken cancelToken) =>
        db.Follows.AnyAsync(f => f.FollowerId == readerId && f.FollowedId == memberId, cancelToken);

    private async Task<PaginationDTO<FollowedMemberDTO>> listAsync(Guid memberId, Expression<Func<Follow, bool>> which,
        Expression<Func<Follow, Guid>> whom, Guid readerId, QueryPageDTO query, CancellationToken cancelToken)
    {
        await checkVisibleAsync(memberId, cancelToken);
        return await db.Follows.Where(which)
            .Join(members.VisibleMembers, whom, member => member.Id, (follow, member) => new { follow, member })
            .OrderByDescending(f => f.follow.CreatedAt).ThenBy(f => f.member.Id)
            .Select(f => new FollowedMemberDTO
            {
                Id = f.member.Id,
                UserName = f.member.UserName,
                DisplayName = f.member.DisplayName,
                MainPhotoId = f.member.MainPhotoId,
                IsFollowing = db.Follows.Any(own => own.FollowerId == readerId && own.FollowedId == f.member.Id)
            })
            .PerformQuery(query, cancelToken);
    }
}
