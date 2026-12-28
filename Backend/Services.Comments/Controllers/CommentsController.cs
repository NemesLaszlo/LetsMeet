using System.ComponentModel.DataAnnotations;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Comments.Models.DTOs;
using LetsMeet.Services.Comments.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Comments.Controllers;

/// <summary>The comments of an activity. The hub <c>/hubs/comments</c> tells about new ones.</summary>
[ApiController]
[Route("api/activities/{id:guid}/comments")]
[Authorize(nameof(Permission.Public))]
public class CommentsController(ICommentService comments, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>A part of the comments, newest first.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet]
    public Task<CommentListDTO> List(Guid id, [FromQuery] QueryCommentDTO query, CancellationToken cancelToken) =>
        comments.ListAsync(id, query, cancelToken);

    /// <summary>What was added and removed after a number. A page asks this after each new connection and when it sees a gap.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    /// <param name="id">The activity.</param>
    /// <param name="after"><c>lastSequence</c> of the last answer.</param>
    /// <param name="cancelToken">Stops the work.</param>
    [HttpGet("changes")]
    public Task<CommentChangesDTO> ListChanges(Guid id, [FromQuery, Required, Range(0, long.MaxValue)] long? after, CancellationToken cancelToken) =>
        comments.ListChangesAsync(id, after!.Value, cancelToken);

    /// <summary>Writes a comment. 200 instead of 201: it was stored before, and this is what was stored.</summary>
    /// <remarks>Errors: ActivityNotFound, CommentIdTaken, TooManyComments.</remarks>
    [HttpPost]
    [ProducesResponseType<CommentDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<CommentDTO>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CommentDTO>> Create(Guid id, [FromBody] CreateCommentDTO comment, CancellationToken cancelToken)
    {
        var saved = await comments.CreateAsync(id, User.GetAccountId(), comment, cancelToken);
        return StatusCode(saved.IsNew ? StatusCodes.Status201Created : StatusCodes.Status200OK, saved.Comment);
    }

    /// <summary>Removes a comment: the author, the host or a moderator. Nothing changes when it is removed already.</summary>
    /// <remarks>Errors: Forbidden, ActivityNotFound, CommentNotFound.</remarks>
    [HttpDelete("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, Guid commentId, CancellationToken cancelToken)
    {
        var isModerator = (await authorization.AuthorizeAsync(User, nameof(Permission.Moderator))).Succeeded;
        await comments.DeleteAsync(id, commentId, User.GetAccountId(), isModerator, cancelToken);
        return NoContent();
    }
}
