namespace LetsMeet.Services.Members.Models.Members.DTOs;

/// <summary>One's own page, with what nobody else sees.</summary>
public class OwnMemberDTO : MemberDTO
{
    /// <summary>Whether mails tell about changes of the activities that the member attends.</summary>
    public required bool NotifyByEmail { get; init; }
}
