namespace LetsMeet.Common.Services.Accounts;

/// <summary>What the features may know about an account.</summary>
public class AccountInfo
{
    /// <summary>It never changes. A name can.</summary>
    public required Guid Id { get; init; }

    /// <summary>The name to sign in with.</summary>
    public required string UserName { get; init; }

    /// <summary>The name to show.</summary>
    public required string DisplayName { get; init; }

    /// <summary>The address, if the person has confirmed it. Null: no mail goes to this account.</summary>
    public string? ConfirmedEmail { get; init; }

    /// <summary>An administrator has disabled the account. The person cannot sign in, and nobody sees the member.</summary>
    public required bool Disabled { get; init; }
}
