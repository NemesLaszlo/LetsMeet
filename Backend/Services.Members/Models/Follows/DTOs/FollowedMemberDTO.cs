using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Members.Models.Follows.DTOs;

/// <summary>An entry in a list of followers, or of those whom a member follows.</summary>
public class FollowedMemberDTO : MemberCardDTO
{
    /// <summary>Whether the reader follows this member.</summary>
    public required bool IsFollowing { get; init; }
}
