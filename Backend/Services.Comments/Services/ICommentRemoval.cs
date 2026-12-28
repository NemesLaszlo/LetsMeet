using LetsMeet.Services.Comments.Models.DTOs;

namespace LetsMeet.Services.Comments.Services;

/// <summary>Removes comments, whoever has decided it: the author, the host or a moderator.</summary>
public interface ICommentRemoval
{
    /// <summary>
    /// Empties a comment and remembers that it is removed. When the context has a transaction it works in that one, otherwise in one of its
    /// own.
    /// </summary>
    /// <param name="id">The comment.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <returns>
    /// What to give to <see cref="ICommentSender.SendRemovedAsync"/> after the commit. Null when there is no such comment any more.
    /// </returns>
    Task<CommentRemovedDTO?> RemoveAsync(Guid id, CancellationToken cancelToken);
}
