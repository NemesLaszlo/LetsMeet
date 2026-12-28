using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members.Services.Members;

internal sealed class MailAddressQuery(IAccountQuery accounts, IMembersDbContext db) : IMailAddressQuery
{
    // A member without a row has never switched the mails off.
    public Task<string?> FindAsync(Guid accountId, CancellationToken cancelToken) => accounts.Accounts
        .Where(a => a.Id == accountId && !a.Disabled && !db.Members.Any(m => m.Id == a.Id && !m.NotifyByEmail))
        .Select(a => a.ConfirmedEmail)
        .SingleOrDefaultAsync(cancelToken);
}
