using LetsMeet.Common.Models.DTOs;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;

namespace LetsMeet.Services.Members.Services.Members;

internal sealed class MemberVisibility(IAccountQuery accounts, IMembersDbContext db) : IMemberVisibility
{
    // It starts at the accounts, because a member who has never changed anything has no row in Members.
    public IQueryable<MemberCardDTO> VisibleMembers => accounts.Accounts
        .Where(account => !account.Disabled)
        .LeftJoin(db.Members, account => account.Id, member => member.Id, (account, member) => new MemberCardDTO
        {
            Id = account.Id,
            UserName = account.UserName,
            DisplayName = account.DisplayName,
            MainPhotoId = member!.MainPhotoId // part of a query: without a row it is null and does not fail
        });
}
