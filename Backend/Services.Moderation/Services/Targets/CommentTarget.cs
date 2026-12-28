using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Services;
using LetsMeet.Services.Comments;
using LetsMeet.Services.Comments.Services;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services.Targets;

internal sealed class CommentTarget(ICommentsDbContext db, IActivitiesDbContext activitiesDb, IActivityVisibility visibility, IMemberVisibility members,
    ICommentRemoval removal, ICommentSender sender) : IReportTarget
{
    public ReportKind Kind => ReportKind.Comment;

    public Task<Guid?> FindOwnerAsync(Guid id, CancellationToken cancelToken) =>
        db.Comments.Where(c => c.Id == id && c.RemovedSequence == null)
            .Join(visibility.VisibleActivities, comment => comment.ActivityId, activity => activity.Id, (comment, _) => comment)
            .Join(members.VisibleMembers, comment => comment.AuthorId, author => author.Id, (_, author) => (Guid?)author.Id)
            .SingleOrDefaultAsync(cancelToken);

    public Task<ReportTargetDTO?> DescribeAsync(Guid id, CancellationToken cancelToken) =>
        db.Comments.Where(c => c.Id == id && c.RemovedSequence == null)
            .Join(activitiesDb.Activities, comment => comment.ActivityId, activity => activity.Id, (comment, activity) => new ReportTargetDTO
            {
                Title = activity.Title,
                Text = comment.Body,
                ActivityId = visibility.VisibleActivities.Any(v => v.Id == activity.Id) ? activity.Id : null,
                PhotoId = null
            }).SingleOrDefaultAsync(cancelToken);

    public async Task<Func<Task>?> RemoveAsync(Guid id, Guid moderatorId, CancellationToken cancelToken) =>
        await removal.RemoveAsync(id, cancelToken) is { } removed ? () => sender.SendRemovedAsync(removed) : null;
}
