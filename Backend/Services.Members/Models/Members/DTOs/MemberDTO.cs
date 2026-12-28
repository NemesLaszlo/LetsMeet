using LetsMeet.Common.Models.DTOs;
using LetsMeet.Services.Members.Models.Photos.DTOs;

namespace LetsMeet.Services.Members.Models.Members.DTOs;

/// <summary>The page of a member.</summary>
public class MemberDTO : MemberCardDTO
{
    /// <summary>What the member wrote about themselves. Plain text, perhaps empty.</summary>
    public required string Bio { get; init; }

    /// <summary>The main photo first, then the newest.</summary>
    public required IReadOnlyList<PhotoDTO> Photos { get; init; }

    /// <summary>How many visible members follow this one.</summary>
    public required int FollowerCount { get; init; }

    /// <summary>How many visible members this one follows.</summary>
    public required int FollowingCount { get; init; }

    /// <summary>Whether the reader follows this member.</summary>
    public required bool IsFollowing { get; init; }
}
