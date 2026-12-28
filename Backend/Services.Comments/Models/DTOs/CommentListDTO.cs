namespace LetsMeet.Services.Comments.Models.DTOs;

/// <summary>A part of the comments of an activity.</summary>
public class CommentListDTO
{
    /// <summary>Newest first.</summary>
    public required IReadOnlyList<CommentDTO> Items { get; init; }

    /// <summary>
    /// Everything up to this number is known now. Ask for the changes after it. In a part that was asked for with <c>before</c> do not use it:
    /// that part says nothing about newer ones.
    /// </summary>
    public required long LastSequence { get; init; }

    /// <summary>There are older ones. Send the smallest <c>sequence</c> as <c>before</c> to get them.</summary>
    public required bool HasMore { get; init; }
}
