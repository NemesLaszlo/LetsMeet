namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>What happened to the comments of an activity since a number.</summary>
public class CommentChangesDTO
{
    /// <summary>The new ones, oldest first. One that was removed again is not here.</summary>
    public required IReadOnlyList<CommentDTO> Added { get; init; }

    /// <summary>The ids of those that were removed. The page may never have had some of them.</summary>
    public required IReadOnlyList<Guid> RemovedIds { get; init; }

    /// <summary>Everything up to this number is known now. The next question asks for what came after it.</summary>
    public required long LastSequence { get; init; }

    /// <summary>There was more than one answer holds. Ask again at once.</summary>
    public required bool More { get; init; }
}
