using LetsMeet.Services.Comments.Models.DTOs;

namespace LetsMeet.Services.Comments.Services;

/// <summary>The comments of an activity.</summary>
public interface ICommentService
{
    /// <summary>A part of the comments, newest first.</summary>
    Task<CommentListDTO> ListAsync(Guid activityId, QueryCommentDTO query, CancellationToken cancelToken);

    /// <summary>What was added and removed after a number.</summary>
    Task<CommentChangesDTO> ListChangesAsync(Guid activityId, long after, CancellationToken cancelToken);

    /// <summary>Stores a comment, and then tells the open pages about it.</summary>
    /// <returns>The comment as it is stored, and false when it was stored before.</returns>
    Task<(CommentDTO Comment, bool IsNew)> CreateAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken);

    /// <summary>Removes a comment as its author, the host or a moderator. Does nothing when it is removed already.</summary>
    Task DeleteAsync(Guid activityId, Guid commentId, Guid memberId, bool isModerator, CancellationToken cancelToken);
}
