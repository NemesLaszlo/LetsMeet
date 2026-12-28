using LetsMeet.Common.Services.Saving;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Common.Services.Accounts;

/// <summary>For the moment in which somebody deletes the account and still has a request on its way.</summary>
public static class AccountGone
{
    /// <summary>
    /// Saves something of an account. When the database refuses it because the account is gone, the answer is that of a session that has
    /// ended.
    /// </summary>
    /// <param name="accounts">The accounts.</param>
    /// <param name="accountId">The account.</param>
    /// <param name="save">Saves it. A transaction has to begin and end in here, because after an error nothing can be read in it any more.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <returns>The result of <paramref name="save"/>.</returns>
    public static async Task<T> SaveForAsync<T>(this IAccountQuery accounts, Guid accountId, Func<Task<T>> save, CancellationToken cancelToken)
    {
        try
        {
            return await save();
        }
        catch (Exception ex) when (ex is DbUpdateException || ex.IsDeadlock())
        {
            // Each engine reports a missing row in its own way, so look for it instead. While somebody deletes the account, it can also be a
            // deadlock.
            if (await accounts.Accounts.AnyAsync(a => a.Id == accountId, cancelToken))
                throw;

            throw Errors.LoginRequired();
        }
    }

    /// <summary>The same for work without a result.</summary>
    /// <inheritdoc cref="SaveForAsync{T}"/>
    public static Task SaveForAsync(this IAccountQuery accounts, Guid accountId, Func<Task> save, CancellationToken cancelToken) =>
        accounts.SaveForAsync(accountId, async () =>
        {
            await save();
            return true;
        }, cancelToken);
}
