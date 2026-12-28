namespace LetsMeet.Common.Services.Members;

/// <summary>
/// The one rule for who gets mails about activities. The implementation is in <c>Services.Members</c>, which already needs the project of the
/// mails, through <c>Services.FileStorage</c> and <c>Services.App</c>.
/// </summary>
public interface IMailAddressQuery
{
    /// <summary>
    /// The address of a member for mails about activities. Null when there is none to send to: the account is gone or disabled, its address
    /// is not confirmed, or the member does not want these mails.
    /// </summary>
    Task<string?> FindAsync(Guid accountId, CancellationToken cancelToken);
}
