using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Members;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services.Targets;

internal sealed class MemberTarget(IMembersDbContext db, IMemberVisibility members, IAccountQuery accounts) : IReportTarget
{
    public ReportKind Kind => ReportKind.Member;

    public Task<Guid?> FindOwnerAsync(Guid id, CancellationToken cancelToken) =>
        members.VisibleMembers.Where(m => m.Id == id).Select(m => (Guid?)m.Id).SingleOrDefaultAsync(cancelToken);

    // It starts at the accounts, because a member who has never changed anything has no row in Members.
    public Task<ReportTargetDTO?> DescribeAsync(Guid id, CancellationToken cancelToken) =>
        accounts.Accounts.Where(a => a.Id == id).Select(a => new ReportTargetDTO
        {
            Title = null,
            Text = db.Members.Where(m => m.Id == a.Id).Select(m => m.Bio).FirstOrDefault() ?? "",
            ActivityId = null,
            PhotoId = null
        }).SingleOrDefaultAsync(cancelToken);

    /// <summary>Only an administrator can disable or delete an account, and not here.</summary>
    public Task<Func<Task>?> RemoveAsync(Guid id, Guid moderatorId, CancellationToken cancelToken) =>
        throw Errors.InvalidInput("A member cannot be removed with a report.");
}
