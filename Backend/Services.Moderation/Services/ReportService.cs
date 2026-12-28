using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Services.Moderation.Services.Targets;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services;

internal sealed class ReportService(IModerationDbContext db, IEnumerable<IReportTarget> targets, IAccountQuery accounts, TimeProvider time) : IReportService
{
    private static readonly TimeSpan day = TimeSpan.FromDays(1);

    public async Task<(Guid Id, bool IsNew)> CreateAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken)
    {
        // First of all: a report whose answer got lost is sent again, and that is not another one.
        if (await findAsync() is { } earlier)
            return (earlier, false);
        var ownerId = await findOwnerAsync();
        if (ownerId == reporterId)
            throw Errors.CannotReportOwn();
        var now = time.GetUtcNow().UtcDateTime;
        await checkLimitAsync(reporterId, now, cancelToken);
        // The thing can be removed in this moment. The report is then about something that is gone, as when its owner removes it a moment later.
        var report = new Report
        {
            ReporterId = reporterId,
            ReportedMemberId = ownerId,
            Kind = input.Kind,
            TargetId = input.TargetId,
            Reason = input.Reason,
            Text = input.Text?.Trim() ?? "",
            CreatedAt = now
        };
        db.Reports.Add(report);
        try
        {
            await accounts.SaveForAsync(reporterId, () => db.SaveChangesAsync(cancelToken), cancelToken);
        }
        catch (DbUpdateException)
        {
            // Another request of the reporter was faster.
            if (await findAsync() is { } other)
                return (other, false);
            await findOwnerAsync(); // the account of the owner can be gone since the first look
            throw;
        }
        return (report.Id, true);

        Task<Guid?> findAsync() => db.Reports.Where(r => r.ReporterId == reporterId && r.Kind == input.Kind && r.TargetId == input.TargetId)
            .Select(r => (Guid?)r.Id).SingleOrDefaultAsync(cancelToken);

        async Task<Guid> findOwnerAsync() => await targets.Single(t => t.Kind == input.Kind).FindOwnerAsync(input.TargetId, cancelToken)
            ?? throw Errors.ReportTargetNotFound();
    }

    private async Task checkLimitAsync(Guid reporterId, DateTime now, CancellationToken cancelToken)
    {
        // The one that has to be a day old before the next is allowed. Two requests at once can pass the limit by one.
        var blocking = await db.Reports.Where(r => r.ReporterId == reporterId && r.CreatedAt > now - day).OrderByDescending(r => r.CreatedAt)
            .Skip(ReportLimits.MaxPerDay - 1).Select(r => (DateTime?)r.CreatedAt).FirstOrDefaultAsync(cancelToken);
        if (blocking is { } oldest)
            throw Errors.TooManyReports(oldest + day - now);
    }
}
