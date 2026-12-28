using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Members;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services.Targets;

internal sealed class PhotoTarget(IMembersDbContext db, IMemberVisibility members, IPhotoRemoval removal, IFileCleaner cleaner) : IReportTarget
{
    public ReportKind Kind => ReportKind.Photo;

    public Task<Guid?> FindOwnerAsync(Guid id, CancellationToken cancelToken) =>
        db.Photos.Where(p => p.Id == id).Join(members.VisibleMembers, photo => photo.MemberId, owner => owner.Id, (_, owner) => (Guid?)owner.Id)
            .SingleOrDefaultAsync(cancelToken);

    public Task<ReportTargetDTO?> DescribeAsync(Guid id, CancellationToken cancelToken) =>
        db.Photos.Where(p => p.Id == id).Select(p => new ReportTargetDTO
        {
            Title = null,
            Text = null,
            ActivityId = null,
            PhotoId = members.VisibleMembers.Any(m => m.Id == p.MemberId) ? p.Id : null
        }).SingleOrDefaultAsync(cancelToken);

    public async Task<Func<Task>?> RemoveAsync(Guid id, Guid moderatorId, CancellationToken cancelToken) =>
        await removal.RemoveAsync(id, cancelToken) is { } cleanup ? () => cleaner.DeleteAsync(cleanup) : null;
}
