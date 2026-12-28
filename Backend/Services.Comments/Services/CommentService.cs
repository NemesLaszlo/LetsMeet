using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Services;
using LetsMeet.Services.Comments.Models;
using LetsMeet.Services.Comments.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Comments.Services;

internal sealed class CommentService(ICommentsDbContext db, IActivitiesDbContext activitiesDb, IActivityVisibility visibility, IMemberVisibility members,
    IAccountQuery accounts, ICommentRemoval removal, ICommentSender sender, IOptionsMonitor<CommentSettings> settings, TimeProvider time) : ICommentService
{
    private static readonly TimeSpan minute = TimeSpan.FromMinutes(1);

    public async Task<CommentListDTO> ListAsync(Guid activityId, QueryCommentDTO query, CancellationToken cancelToken)
    {
        var last = await lastSequenceAsync(activityId, cancelToken);
        var comments = db.Comments.Where(c => c.ActivityId == activityId && c.RemovedSequence == null && c.Sequence <= last);
        if (query.Before is { } before)
            comments = comments.Where(c => c.Sequence < before);
        // One more than asked for tells whether there are older ones.
        var items = await dtosOf(comments).OrderByDescending(c => c.Sequence).Take(query.Count + 1).ToListAsync(cancelToken);
        return new CommentListDTO { Items = items[..Math.Min(items.Count, query.Count)], LastSequence = last, HasMore = items.Count > query.Count };
    }

    public async Task<CommentChangesDTO> ListChangesAsync(Guid activityId, long after, CancellationToken cancelToken)
    {
        var last = await lastSequenceAsync(activityId, cancelToken);
        // By numbers and not by rows, so that an answer without any comment also brings the page forward.
        var until = last - after > CommentLimits.ChangesCount ? after + CommentLimits.ChangesCount : last;
        var comments = db.Comments.Where(c => c.ActivityId == activityId);
        return new CommentChangesDTO
        {
            // One that is removed by now is left out, also when its removal has a number that the page asks for later.
            Added = await dtosOf(comments.Where(c => c.Sequence > after && c.Sequence <= until && c.RemovedSequence == null))
                .OrderBy(c => c.Sequence).ToListAsync(cancelToken),
            RemovedIds = await comments.Where(c => c.RemovedSequence > after && c.RemovedSequence <= until)
                .OrderBy(c => c.RemovedSequence).Select(c => c.Id).ToListAsync(cancelToken),
            LastSequence = until,
            More = until < last
        };
    }

    public async Task<(CommentDTO Comment, bool IsNew)> CreateAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
    {
        (CommentDTO Comment, bool IsNew) result = (null!, false);
        try
        {
            await accounts.SaveForAsync(authorId, async () => result = await storeAsync(activityId, authorId, input, cancelToken), cancelToken);
        }
        catch (DbUpdateException)
        {
            // The same id at the same moment. For the same activity it would have waited for the row and found the other one.
            if (!await db.Comments.AnyAsync(c => c.Id == input.Id, cancelToken))
                throw;
            throw Errors.CommentIdTaken();
        }
        if (result.IsNew)
            await sender.SendAddedAsync(result.Comment);
        return result;
    }

    public async Task DeleteAsync(Guid activityId, Guid commentId, Guid memberId, bool isModerator, CancellationToken cancelToken)
    {
        // The host and the author never change, so this needs no lock.
        var hostId = await visibility.VisibleActivities.Where(a => a.Id == activityId).Select(a => (Guid?)a.HostId).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.ActivityNotFound();
        var comment = await dtosOf(db.Comments.Where(c => c.Id == commentId && c.ActivityId == activityId)).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.CommentNotFound();
        if (comment.Author.Id != memberId && hostId != memberId && !isModerator)
            throw Errors.Forbidden();
        if (await removal.RemoveAsync(commentId, cancelToken) is { } removed)
            await sender.SendRemovedAsync(removed);
    }

    private async Task<(CommentDTO Comment, bool IsNew)> storeAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
    {
        await using var transaction = await activitiesDb.BeginAsync(cancelToken);
        await activitiesDb.LockAsync(activityId, cancelToken);
        if (!await visibility.VisibleActivities.AnyAsync(a => a.Id == activityId, cancelToken))
            throw Errors.ActivityNotFound();
        // Before the limit: a comment whose answer got lost is sent again, and that is not another one.
        var stored = await db.Comments.Where(c => c.Id == input.Id).Select(c => new { c.ActivityId, c.AuthorId }).SingleOrDefaultAsync(cancelToken);
        if (stored == null)
        {
            var now = time.GetUtcNow().UtcDateTime;
            await checkLimitAsync(authorId, now, cancelToken);
            db.Comments.Add(new Comment
            {
                Id = input.Id,
                ActivityId = activityId,
                AuthorId = authorId,
                Body = input.Body.Trim(),
                Sequence = await activitiesDb.NextSequenceAsync(activityId, cancelToken),
                CreatedAt = now
            });
            await db.SaveChangesAsync(cancelToken);
        }
        else if (stored.ActivityId != activityId || stored.AuthorId != authorId)
        {
            throw Errors.CommentIdTaken();
        }
        // Without an author whom others see, the account is disabled and its session over. Nothing of it stays then.
        var comment = await dtosOf(db.Comments.Where(c => c.Id == input.Id)).SingleOrDefaultAsync(cancelToken) ?? throw Errors.LoginRequired();
        await transaction.CommitAsync(cancelToken);
        return (comment, stored == null);
    }

    private async Task checkLimitAsync(Guid authorId, DateTime now, CancellationToken cancelToken)
    {
        // The one that has to be a minute old before the next is allowed. Requests for several activities at once can pass the limit by a few.
        var blocking = await db.Comments.Where(c => c.AuthorId == authorId && c.CreatedAt > now - minute).OrderByDescending(c => c.CreatedAt)
            .Skip(settings.CurrentValue.MaxPerMinute - 1).Select(c => (DateTime?)c.CreatedAt).FirstOrDefaultAsync(cancelToken);
        if (blocking is { } oldest)
            throw Errors.TooManyComments(oldest + minute - now);
    }

    // Every read begins with this one and answers only up to it. What is committed after it has a higher number and comes with the next question.
    private async Task<long> lastSequenceAsync(Guid activityId, CancellationToken cancelToken) =>
        await visibility.VisibleActivities.Where(a => a.Id == activityId).Select(a => (long?)a.CommentSequence).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.ActivityNotFound();

    private IQueryable<CommentDTO> dtosOf(IQueryable<Comment> comments) => comments
        .Join(members.VisibleMembers, comment => comment.AuthorId, author => author.Id, (comment, author) => new CommentDTO
        {
            Id = comment.Id,
            ActivityId = comment.ActivityId,
            Author = author,
            Body = comment.Body,
            Sequence = comment.Sequence,
            CreatedAt = comment.CreatedAt
        });
}
