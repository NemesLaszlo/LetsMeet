namespace LetsMeet.Common.Models.DTOs;

/// <summary>A member as lists show them: the name and the main photo.</summary>
public class MemberCardDTO
{
    /// <summary>The id of the account. Links use it, because names can change.</summary>
    public required Guid Id { get; init; }

    public required string UserName { get; init; }

    /// <summary>The name to show.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Null when the member has no photo. The page then shows initials.</summary>
    public required Guid? MainPhotoId { get; init; }
}
