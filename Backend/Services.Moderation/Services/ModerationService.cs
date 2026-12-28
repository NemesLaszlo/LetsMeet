using System.Data;
using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Common.Models.DTOs;
using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Members;
using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;
using LetsMeet.Services.Moderation.Services.Targets;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation.Services;

internal sealed class ModerationService(IModerationDbContext db, IMembersDbContext membersDb, IEnumerable<IReportTarget> targets, IMemberVisibility members,
    IAccountQuery accounts, TimeProvider time) : IModerationService
{
    public async Task<ModerationSummaryDTO> GetSummaryAsync(CancellationToken cancelToken) =>
        new() { OpenReports = await db.Reports.CountAsync(r => r.State == ReportState.Open, cancelToken) };

    public Task<PaginationDTO<ReportSummaryDTO>> ListReportsAsync(QueryReportDTO query, CancellationToken cancelToken) =>
        db.Reports.AsNoTracking().Where(r => r.State == query.State).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .PerformQuery(query, async page =>
            {
                var cards = await cardsAsync([.. page.Select(r => r.ReportedMemberId)], cancelToken);
                return page.Select(r => new ReportSummaryDTO
                {
                    Id = r.Id,
                    Kind = r.Kind,
                    Reason = r.Reason,
                    State = r.State,
                    ReportedMember = cardOf(cards, r.ReportedMemberId),
                    CreatedAt = r.CreatedAt
                });
            }, cancelToken);

    public async Task<ReportDTO> GetReportAsync(Guid id, Guid moderatorId, CancellationToken cancelToken)
    {
        var report = await findAsync(id, cancelToken);
        var cards = await cardsAsync([report.ReportedMemberId, report.ReporterId], cancelToken);
        // Moderators can be reported too, and nobody learns who has reported them. The text can give it away.
        var isAboutReader = report.ReportedMemberId == moderatorId;
        return new ReportDTO
        {
            Id = report.Id,
            Kind = report.Kind,
            Reason = report.Reason,
            State = report.State,
            ReportedMember = cardOf(cards, report.ReportedMemberId),
            CreatedAt = report.CreatedAt,
            Text = isAboutReader ? "" : report.Text,
            Reporter = isAboutReader ? null : cardOf(cards, report.ReporterId),
            TargetId = report.TargetId,
            Target = await targetOf(report.Kind).DescribeAsync(report.TargetId, cancelToken),
            Resolution = report.Resolution,
            ClosedAt = report.ClosedAt
        };
    }

    public async Task CloseReportAsync(Guid id, Guid moderatorId, bool mayJudgeSelf, ReportResolution resolution, CancellationToken cancelToken)
    {
        var report = await findAsync(id, cancelToken);
        // All reports about a thing concern the same member, so this holds for the others that are closed with it.
        if (report.ReportedMemberId == moderatorId && !mayJudgeSelf)
            throw Errors.CannotJudgeSelf();
        // Each statement sees what others have committed by then. With the default of MySQL, one that waited would go on with what was there before.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        // The thing before its reports: when everybody who needs both takes them in this order, nobody waits for somebody who waits for them.
        var finish = resolution == ReportResolution.Removed ? await targetOf(report.Kind).RemoveAsync(report.TargetId, moderatorId, cancelToken) : null;
        // From here on only by their keys: a change that searches for its rows also stops at those that somebody else holds. SQL Server then
        // ends one of two moderators who decide about different things.
        var ids = await db.Reports.Where(r => r.Kind == report.Kind && r.TargetId == report.TargetId && r.State == ReportState.Open)
            .Select(r => r.Id).ToListAsync(cancelToken);
        var aboutThing = db.Reports.Where(r => ids.Contains(r.Id));
        // Changes nothing, but holds the reports until the commit. Another moderator with a report about the same thing waits here.
        await aboutThing.ExecuteUpdateAsync(r => r.SetProperty(x => x.State, x => x.State), cancelToken);
        if (!await db.Reports.AnyAsync(r => r.Id == id && r.State == ReportState.Open, cancelToken))
            throw Errors.ReportAlreadyClosed(); // without a commit, so a removal is taken back
        var closedAt = time.GetUtcNow().UtcDateTime;
        await aboutThing.Where(r => r.State == ReportState.Open).ExecuteUpdateAsync(r => r
            .SetProperty(x => x.State, ReportState.Closed)
            .SetProperty(x => x.Resolution, resolution)
            .SetProperty(x => x.ClosedAt, closedAt)
            .SetProperty(x => x.ClosedById, moderatorId), cancelToken);
        await transaction.CommitAsync(cancelToken);
        if (finish != null)
            await finish();
    }

    public async Task ClearBioAsync(Guid memberId, CancellationToken cancelToken)
    {
        if (!await accounts.Accounts.AnyAsync(a => a.Id == memberId, cancelToken))
            throw Errors.MemberNotFound();
        // Without a row there is no text either.
        await membersDb.Members.Where(m => m.Id == memberId).ExecuteUpdateAsync(m => m.SetProperty(x => x.Bio, ""), cancelToken);
    }

    private IReportTarget targetOf(ReportKind kind) => targets.Single(t => t.Kind == kind);

    private async Task<Report> findAsync(Guid id, CancellationToken cancelToken) =>
        await db.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancelToken) ?? throw Errors.ReportNotFound();

    private Task<Dictionary<Guid, MemberCardDTO>> cardsAsync(Guid?[] ids, CancellationToken cancelToken)
    {
        Guid[] wanted = [.. ids.OfType<Guid>().Distinct()];
        return members.VisibleMembers.Where(m => wanted.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancelToken);
    }

    private static MemberCardDTO? cardOf(Dictionary<Guid, MemberCardDTO> cards, Guid? id) => id is { } known ? cards.GetValueOrDefault(known) : null;
}
