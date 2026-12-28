using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Services.Members.Models.Photos.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Members;

internal sealed class MemberService(IMembersDbContext db, IMemberVisibility members, IAccountQuery accounts) : IMemberService
{
    public async Task<MemberDTO> GetAsync(Guid id, Guid readerId, CancellationToken cancelToken)
    {
        var row = await rowAsync(id, cancelToken);
        return await findAsync(row, readerId, cancelToken) ?? throw Errors.MemberNotFound();
    }

    public async Task<OwnMemberDTO> GetOwnAsync(Guid id, CancellationToken cancelToken)
    {
        var row = await rowAsync(id, cancelToken);
        var page = await findAsync(row, id, cancelToken);

        // Whoever is not visible has a disabled account or none any more, so the session is over.
        if (page == null)
            throw Errors.LoginRequired();

        return new OwnMemberDTO
        {
            Id = page.Id,
            UserName = page.UserName,
            DisplayName = page.DisplayName,
            MainPhotoId = page.MainPhotoId,
            Bio = page.Bio,
            Photos = page.Photos,
            FollowerCount = page.FollowerCount,
            FollowingCount = page.FollowingCount,
            IsFollowing = page.IsFollowing,
            NotifyByEmail = row.NotifyByEmail
        };
    }

    public async Task<OwnMemberDTO> UpdateOwnAsync(Guid id, UpdateMemberDTO input, CancellationToken cancelToken)
    {
        var isThere = await updateAsync(id, input, cancelToken);
        if (!isThere)
        {
            await accounts.SaveForAsync(id, () => db.AddRowAsync(id, cancelToken), cancelToken);
            await updateAsync(id, input, cancelToken);
        }

        return await GetOwnAsync(id, cancelToken);
    }

    /// <returns>False when the member has no row yet.</returns>
    private async Task<bool> updateAsync(Guid id, UpdateMemberDTO input, CancellationToken cancelToken)
    {
        var changed = await db.Members.Where(m => m.Id == id).ExecuteUpdateAsync(m => m
            .SetProperty(x => x.Bio, input.Bio.Trim())
            .SetProperty(x => x.NotifyByEmail, input.NotifyByEmail), cancelToken);
        return changed > 0;
    }

    // Without a row the defaults of the class hold.
    private async Task<Member> rowAsync(Guid id, CancellationToken cancelToken) =>
        await db.Members.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancelToken) ?? new Member { Id = id };

    private async Task<MemberDTO?> findAsync(Member row, Guid readerId, CancellationToken cancelToken)
    {
        // Values of their own, because the database cannot read the properties of an object.
        var id = row.Id;
        var mainPhotoId = row.MainPhotoId;
        var bio = row.Bio;

        var photos = await db.Photos.Where(p => p.MemberId == id)
            .Select(p => new PhotoDTO { Id = p.Id, IsMain = p.Id == mainPhotoId, Width = p.Width, Height = p.Height, CreatedAt = p.CreatedAt })
            .OrderByDescending(p => p.IsMain).ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .ToListAsync(cancelToken);

        return await members.VisibleMembers.Where(m => m.Id == id).Select(m => new MemberDTO
        {
            Id = m.Id,
            UserName = m.UserName,
            DisplayName = m.DisplayName,
            MainPhotoId = mainPhotoId,
            Bio = bio,
            Photos = photos,
            FollowerCount = db.Follows.Where(f => f.FollowedId == id).Join(members.VisibleMembers, f => f.FollowerId, v => v.Id, (f, v) => v.Id).Count(),
            FollowingCount = db.Follows.Where(f => f.FollowerId == id).Join(members.VisibleMembers, f => f.FollowedId, v => v.Id, (f, v) => v.Id).Count(),
            IsFollowing = db.Follows.Any(f => f.FollowerId == readerId && f.FollowedId == id)
        }).SingleOrDefaultAsync(cancelToken);
    }
}
