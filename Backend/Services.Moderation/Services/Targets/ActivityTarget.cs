using LetsMeet.Services.Activities;
using LetsMeet.Services.Activities.Services;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services.Targets;

internal sealed class ActivityTarget(IActivitiesDbContext db, IActivityVisibility visibility, IActivityRemoval removal) : IReportTarget
{
    public ReportKind Kind => ReportKind.Activity;

    public Task<Guid?> FindOwnerAsync(Guid id, CancellationToken cancelToken) =>
        visibility.VisibleActivities.Where(a => a.Id == id).Select(a => (Guid?)a.HostId).SingleOrDefaultAsync(cancelToken);

    public Task<ReportTargetDTO?> DescribeAsync(Guid id, CancellationToken cancelToken) =>
        db.Activities.Where(a => a.Id == id).Select(a => new ReportTargetDTO
        {
            Title = a.Title,
            Text = a.Description,
            ActivityId = visibility.VisibleActivities.Any(v => v.Id == a.Id) ? a.Id : null,
            PhotoId = null
        }).SingleOrDefaultAsync(cancelToken);

    // The round of mail is written in the transaction, so nothing is left to do.
    public async Task<Func<Task>?> RemoveAsync(Guid id, Guid moderatorId, CancellationToken cancelToken) =>
        await removal.RemoveAsync(id, moderatorId, cancelToken) ? () => Task.CompletedTask : null;
}
