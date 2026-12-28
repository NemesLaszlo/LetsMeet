using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Services.Activities.Models.DTOs;

/// <summary>Somebody who goes to an activity.</summary>
public class AttendeeDTO : MemberCardDTO
{
    public required bool IsHost { get; init; }

    /// <summary>Whether the reader follows this member.</summary>
    public required bool IsFollowing { get; init; }
}
