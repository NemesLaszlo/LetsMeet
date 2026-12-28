using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Models;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Members.Models.Members.DTOs;

/// <summary>What members change about themselves. Names, email and password belong to the account.</summary>
public class UpdateMemberDTO
{
    /// <summary>Plain text. Empty takes it away.</summary>
    [Required(AllowEmptyStrings = true), StringLength(MemberLimits.BioLength), PlainText]
    public required string Bio { get; init; }

    /// <summary>Whether mails tell about changes of the activities that the member attends.</summary>
    public required bool NotifyByEmail { get; init; }
}
