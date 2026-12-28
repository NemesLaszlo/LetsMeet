using LetsMeet.Common;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Saving;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Services.Moderation.Services.Targets;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services;

internal sealed class ReportService(IModerationDbContext db, IEnumerable<IReportTarget> targets, IAccountQuery accounts, TimeProvider time) : IReportService
{
    private static readonly TimeSpan day = TimeSpan.FromDays(1);

    public async Task<SavedReport> CreateAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken)
    {
        // 1. First of all: a report whose answer got lost is sent again, and that is not another one.
        var earlier = await findAsync(reporterId, input, cancelToken);
        if (earlier != null)
            return new SavedReport(earlier.Value, IsNew: false);

        // 2. Check whether this person may report the thing now.
        var ownerId = await findOwnerAsync(input, cancelToken);
        if (ownerId == reporterId)
            throw Errors.CannotReportOwn();
        var now = time.GetUtcNow().UtcDateTime;
        await checkLimitAsync(reporterId, now, cancelToken);

        // 3. Save it. The thing can be removed in this moment. The report is then about something that is gone, as when its owner removes it
        // a moment later.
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
        var isSaved = await trySaveAsync(reporterId, input, cancelToken);
        if (isSaved)
            return new SavedReport(report.Id, IsNew: true);

        var other = await findAsync(reporterId, input, cancelToken);
        return new SavedReport(other!.Value, IsNew: false);
    }

    /// <returns>False when another request of the reporter was faster.</returns>
    private async Task<bool> trySaveAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken)
    {
        try
        {
            return await accounts.SaveForAsync(reporterId, () => db.TrySaveAsync(existsAsync, cancelToken), cancelToken);
        }
        catch (Exception ex) when (ex is DbUpdateException || ex.IsDeadlock())
        {
            // The account of the owner can be gone since the first look.
            await findOwnerAsync(input, cancelToken);
            throw;
        }

        async Task<bool> existsAsync() => await findAsync(reporterId, input, cancelToken) != null;
    }

    private Task<Guid?> findAsync(Guid reporterId, CreateReportDTO input, CancellationToken cancelToken) =>
        db.Reports.Where(r => r.ReporterId == reporterId && r.Kind == input.Kind && r.TargetId == input.TargetId)
            .Select(r => (Guid?)r.Id)
            .SingleOrDefaultAsync(cancelToken);

    private async Task<Guid> findOwnerAsync(CreateReportDTO input, CancellationToken cancelToken)
    {
        var target = targets.Single(t => t.Kind == input.Kind);
        return await target.FindOwnerAsync(input.TargetId, cancelToken) ?? throw Errors.ReportTargetNotFound();
    }

    private async Task checkLimitAsync(Guid reporterId, DateTime now, CancellationToken cancelToken)
    {
        var wait = await db.Reports.Where(r => r.ReporterId == reporterId)
            .Select(r => r.CreatedAt)
            .FindWaitAsync(ReportLimits.MaxPerDay, day, now, cancelToken);
        if (wait != null)
            throw Errors.TooManyReports(wait.Value);
    }
}
