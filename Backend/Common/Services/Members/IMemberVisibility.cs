using LetsMeet.Common.Models.DTOs;

namespace LetsMeet.Common.Services.Members;

/// <summary>
/// The one rule for whom members see. Every list, page, photo and hub method that shows somebody asks here, so a disabled account is gone
/// everywhere at once.
/// </summary>
public interface IMemberVisibility
{
    /// <summary>
    /// The cards of all visible members. Join it in the query of the feature: whoever is missing here is left out there. A thing that belongs
    /// to somebody who is missing answers 404.
    /// </summary>
    IQueryable<MemberCardDTO> VisibleMembers { get; }
}
