using LetsMeet.Common.Services.Accounts;

namespace LetsMeet.Database.Services;

/// <summary>Knows nobody yet, because the application has no accounts. It is still a query, so that the features can join it.</summary>
internal sealed class AccountQuery(AppDb db) : IAccountQuery
{
    public IQueryable<AccountInfo> Accounts => db.Members.Where(_ => false).Select(member => new AccountInfo
    {
        Id = member.Id,
        UserName = "",
        DisplayName = "",
        Disabled = true
    });
}
