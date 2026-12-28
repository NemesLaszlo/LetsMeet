using LetsMeet.Services.Members.Models.Members.DTOs;

namespace LetsMeet.Services.Members.Services.Members;

/// <summary>The pages of the members.</summary>
public interface IMemberService
{
    /// <summary>The page of a member, as the reader sees it.</summary>
    Task<MemberDTO> GetAsync(Guid id, Guid readerId, CancellationToken cancelToken);

    /// <summary>One's own page, with what nobody else sees.</summary>
    Task<OwnMemberDTO> GetOwnAsync(Guid id, CancellationToken cancelToken);

    /// <summary>Changes one's own page.</summary>
    Task<OwnMemberDTO> UpdateOwnAsync(Guid id, UpdateMemberDTO input, CancellationToken cancelToken);
}
