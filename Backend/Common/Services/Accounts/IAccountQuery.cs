namespace LetsMeet.Common.Services.Accounts;

/// <summary>
/// The accounts, for queries. The features know nothing else about them, so they do not depend on how people sign in.
/// </summary>
public interface IAccountQuery
{
    /// <summary>
    /// All accounts, also disabled ones. It reads through the same context as the tables of the features, so a query can join both. What
    /// members see goes through <see cref="Members.IMemberVisibility"/> instead.
    /// </summary>
    IQueryable<AccountInfo> Accounts { get; }
}
