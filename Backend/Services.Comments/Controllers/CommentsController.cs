using System.ComponentModel.DataAnnotations;
using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Services.Comments.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsMeet.Services.Comments.Controllers;

/// <summary>The comments of an activity. The hub <c>/hubs/comments</c> tells about new ones.</summary>
[ApiController]
[Route("api/activities/{id:guid}/comments")]
[Authorize(nameof(Permission.Public))]
public class CommentsController : ControllerBase
{
    /// <summary>A part of the comments, newest first.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    [HttpGet]
    public Task<CommentListDTO> List(Guid id, [FromQuery] QueryCommentDTO query, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>What was added and removed after a number. A page asks this after each new connection and when it sees a gap.</summary>
    /// <remarks>Errors: ActivityNotFound.</remarks>
    /// <param name="id">The activity.</param>
    /// <param name="after"><c>lastSequence</c> of the last answer.</param>
    /// <param name="cancelToken">Stops the work.</param>
    [HttpGet("changes")]
    public Task<CommentChangesDTO> ListChanges(Guid id, [FromQuery, Required, Range(0, long.MaxValue)] long? after, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Writes a comment. 200 instead of 201: it was stored before, and this is what was stored.</summary>
    /// <remarks>Errors: ActivityNotFound, CommentIdTaken, TooManyComments.</remarks>
    [HttpPost]
    [ProducesResponseType<CommentDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<CommentDTO>(StatusCodes.Status201Created)]
    public Task<ActionResult<CommentDTO>> Create(Guid id, [FromBody] CreateCommentDTO comment, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Removes a comment: the author, the host or a moderator. Nothing changes when it is removed already.</summary>
    /// <remarks>Errors: Forbidden, ActivityNotFound, CommentNotFound.</remarks>
    [HttpDelete("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Delete(Guid id, Guid commentId, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
