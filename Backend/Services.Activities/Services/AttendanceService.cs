using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Common.Services.Saving;
using LetsMeet.Services.Activities.Models;
using LetsMeet.Services.Activities.Models.DTOs;
using LetsMeet.Services.Members;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities.Services;

internal sealed class AttendanceService(IActivitiesDbContext db, IMembersDbContext membersDb, IActivityVisibility visibility,
    IMemberVisibility members, IAccountQuery accounts, TimeProvider time) : IAttendanceService
{
    public async Task<PaginationDTO<AttendeeDTO>> ListAsync(Guid activityId, Guid readerId, QueryPageDTO query, CancellationToken cancelToken)
    {
        var hostId = await visibility.VisibleActivities.Where(a => a.Id == activityId).Select(a => (Guid?)a.HostId).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.ActivityNotFound();

        return await db.Attendances.Where(a => a.ActivityId == activityId)
            .Join(members.VisibleMembers, attendance => attendance.MemberId, member => member.Id, (attendance, member) => new { attendance, member })
            .OrderByDescending(a => a.attendance.MemberId == hostId).ThenBy(a => a.attendance.CreatedAt).ThenBy(a => a.attendance.MemberId)
            .Select(a => new AttendeeDTO
            {
                Id = a.member.Id,
                UserName = a.member.UserName,
                DisplayName = a.member.DisplayName,
                MainPhotoId = a.member.MainPhotoId,
                IsHost = a.attendance.MemberId == hostId,
                IsFollowing = membersDb.Follows.Any(f => f.FollowerId == readerId && f.FollowedId == a.attendance.MemberId)
            })
            .PerformQuery(query, cancelToken);
    }

    public Task JoinAsync(Guid activityId, Guid memberId, CancellationToken cancelToken) =>
        accounts.SaveForAsync(memberId, () => db.RunDespiteDeadlocksAsync(() => addAsync(activityId, memberId, cancelToken)), cancelToken);

    public async Task LeaveAsync(Guid activityId, Guid memberId, CancellationToken cancelToken)
    {
        await using var transaction = await db.BeginAsync(cancelToken);
        var (activity, goes) = await lockAsync(activityId, memberId, cancelToken);

        if (activity.HostId == memberId)
            throw Errors.HostCannotLeave();
        if (!goes)
            return;
        if (activity.StartsAt <= now)
            throw Errors.ActivityStarted();

        await db.Attendances.Where(a => a.ActivityId == activityId && a.MemberId == memberId).ExecuteDeleteAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    private DateTime now => time.GetUtcNow().UtcDateTime;

    /// <returns>False when the member goes already.</returns>
    private async Task<bool> addAsync(Guid activityId, Guid memberId, CancellationToken cancelToken)
    {
        await using var transaction = await db.BeginAsync(cancelToken);
        var (activity, goes) = await lockAsync(activityId, memberId, cancelToken);

        if (goes)
            return false;
        if (activity.StartsAt <= now)
            throw Errors.ActivityStarted();
        if (activity.CanceledAt != null)
            throw Errors.ActivityCanceled();

        db.Attendances.Add(new Attendance { ActivityId = activityId, MemberId = memberId, CreatedAt = now });
        await db.SaveChangesAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
        return true;
    }

    // With the lock, nobody joins while the host cancels or deletes, and a mail to all who go forgets nobody.
    private async Task<(Activity Activity, bool Goes)> lockAsync(Guid activityId, Guid memberId, CancellationToken cancelToken)
    {
        await db.LockActivityAsync(activityId, cancelToken);

        var activity = await visibility.VisibleActivities.AsNoTracking().SingleOrDefaultAsync(a => a.Id == activityId, cancelToken)
            ?? throw Errors.ActivityNotFound();
        var goes = await db.Attendances.AnyAsync(a => a.ActivityId == activityId && a.MemberId == memberId, cancelToken);
        return (activity, goes);
    }
}
