using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Services.Saving;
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
        if (query.Before != null)
            comments = comments.Where(c => c.Sequence < query.Before);

        // One more than asked for tells whether there are older ones.
        var items = await dtosOf(comments).OrderByDescending(c => c.Sequence).Take(query.Count + 1).ToListAsync(cancelToken);
        var hasMore = items.Count > query.Count;
        return new CommentListDTO { Items = hasMore ? items[..query.Count] : items, LastSequence = last, HasMore = hasMore };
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

    public async Task<SavedComment> CreateAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
    {
        var saved = await saveAsync(activityId, authorId, input, cancelToken);
        if (saved.IsNew)
            await sender.SendAddedAsync(saved.Comment);

        return saved;
    }

    public async Task DeleteAsync(Guid activityId, Guid commentId, Guid memberId, bool isModerator, CancellationToken cancelToken)
    {
        // The host and the author never change, so this needs no lock.
        var hostId = await visibility.VisibleActivities.Where(a => a.Id == activityId).Select(a => (Guid?)a.HostId).SingleOrDefaultAsync(cancelToken);
        if (hostId == null)
            throw Errors.ActivityNotFound();

        var comment = await dtosOf(db.Comments.Where(c => c.Id == commentId && c.ActivityId == activityId)).SingleOrDefaultAsync(cancelToken);
        if (comment == null)
            throw Errors.CommentNotFound();
        if (comment.Author.Id != memberId && hostId != memberId && !isModerator)
            throw Errors.Forbidden();

        var removed = await removal.RemoveAsync(commentId, cancelToken);
        if (removed != null)
            await sender.SendRemovedAsync(removed);
    }

    private async Task<SavedComment> saveAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
    {
        try
        {
            return await accounts.SaveForAsync(authorId, () => db.RunDespiteDeadlocksAsync(() => storeAsync(activityId, authorId, input, cancelToken)),
                cancelToken);
        }
        catch (DbUpdateException)
        {
            // The same id at the same moment. For the same activity it would have waited for the row and found the other one.
            if (!await db.Comments.AnyAsync(c => c.Id == input.Id, cancelToken))
                throw;

            throw Errors.CommentIdTaken();
        }
    }

    private async Task<SavedComment> storeAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
    {
        await using var transaction = await activitiesDb.BeginAsync(cancelToken);
        await activitiesDb.LockActivityAsync(activityId, cancelToken);
        if (!await visibility.VisibleActivities.AnyAsync(a => a.Id == activityId, cancelToken))
            throw Errors.ActivityNotFound();

        // Before the limit: a comment whose answer got lost is sent again, and that is not another one.
        var stored = await db.Comments.Where(c => c.Id == input.Id).Select(c => new { c.ActivityId, c.AuthorId }).SingleOrDefaultAsync(cancelToken);
        if (stored == null)
            await addAsync(activityId, authorId, input, cancelToken);
        else if (stored.ActivityId != activityId || stored.AuthorId != authorId)
            throw Errors.CommentIdTaken();

        // Without an author whom others see, the account is disabled and its session over. Nothing of it stays then.
        var comment = await dtosOf(db.Comments.Where(c => c.Id == input.Id)).SingleOrDefaultAsync(cancelToken);
        if (comment == null)
            throw Errors.LoginRequired();

        await transaction.CommitAsync(cancelToken);
        return new SavedComment(comment, IsNew: stored == null);
    }

    private async Task addAsync(Guid activityId, Guid authorId, CreateCommentDTO input, CancellationToken cancelToken)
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

    private async Task checkLimitAsync(Guid authorId, DateTime now, CancellationToken cancelToken)
    {
        var wait = await db.Comments.Where(c => c.AuthorId == authorId)
            .Select(c => c.CreatedAt)
            .FindWaitAsync(settings.CurrentValue.MaxPerMinute, minute, now, cancelToken);
        if (wait != null)
            throw Errors.TooManyComments(wait.Value);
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
