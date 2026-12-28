import type { RequestHandler } from 'msw';
import { http } from 'msw/http';
import type {
  ModerationClearBioData,
  ModerationClearBioResponses,
  ModerationCloseReportData,
  ModerationCloseReportResponses,
  ModerationGetReportData,
  ModerationGetReportResponses,
  ModerationGetSummaryData,
  ModerationGetSummaryResponses,
  ModerationListReportsData,
  ModerationListReportsResponses,
  ReportsCreateData,
  ReportsCreateResponses,
  ReportSummaryDto,
  ReportTargetDto,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import type { DemoReport } from '../../mocks/demo/reports';
import { cardOf, pageOf, type World } from '../../mocks/world';

export function moderationMocks(world: World): RequestHandler[] {
  const find = (id: string) => world.reports.find((report) => report.id === id);
  const gone = () => refuse(404, 'ReportNotFound', 'This report does not exist.');
  const isOpen = ({ resolution }: DemoReport) => resolution === 'None';

  return [
    http.all('*/api/moderation/*', () =>
      world.user!.permissions.includes('Moderator')
        ? undefined
        : refuse(403, 'Forbidden', 'Only moderators can do this.'),
    ),
    answer<ModerationGetSummaryData, ModerationGetSummaryResponses>(
      'get',
      '/api/moderation/summary',
      () => ({ openReports: world.reports.filter(isOpen).length }),
    ),
    answer<ModerationListReportsData, ModerationListReportsResponses>(
      'get',
      '/api/moderation/reports',
      ({ query }) => {
        const wantsOpen = query.get('state') !== 'Closed';
        const reports = world.reports
          .filter((report) => isOpen(report) === wantsOpen)
          .sort((one, other) => one.createdAt.localeCompare(other.createdAt));
        return pageOf(
          reports.map((report) => summary(world, report)),
          query,
        );
      },
    ),
    answer<ModerationGetReportData, ModerationGetReportResponses>(
      'get',
      '/api/moderation/reports/{id}',
      ({ path }) => {
        const report = find(path.id);
        if (!report) return gone();
        const { text, reporterId, targetId, resolution, closedAt } = report;
        const isAboutReader = report.reportedMemberId === world.user!.id;
        return {
          ...summary(world, report),
          text: isAboutReader ? '' : text,
          reporter: reporterId && !isAboutReader ? cardOf(world, reporterId) : null,
          targetId,
          target: targetOf(world, report),
          resolution,
          closedAt,
        };
      },
    ),
    answer<ModerationCloseReportData, ModerationCloseReportResponses>(
      'post',
      '/api/moderation/reports/{id}/close',
      async ({ path, body }) => {
        const report = find(path.id);
        if (!report) return gone();
        const { id, permissions } = world.user!;
        if (report.reportedMemberId === id && !permissions.includes('SuperAdmin')) {
          return refuse(403, 'CannotJudgeSelf', 'Another moderator has to decide this.');
        }
        if (!isOpen(report)) return refuse(409, 'ReportAlreadyClosed', 'The report is closed.');
        const { resolution } = await body();
        if (resolution === 'Removed') removeTarget(world, report);
        for (const same of world.reports) {
          if (isOpen(same) && same.targetId === report.targetId) {
            Object.assign(same, { resolution, closedAt: new Date().toISOString() });
          }
        }
      },
    ),
    answer<ModerationClearBioData, ModerationClearBioResponses>(
      'delete',
      '/api/moderation/members/{id}/bio',
      ({ path }) => {
        const member = world.members.find(({ id }) => id === path.id);
        if (!member) return refuse(404, 'MemberNotFound', 'This member is no longer here.');
        member.bio = '';
      },
    ),
    answer<ReportsCreateData, ReportsCreateResponses>('post', '/api/reports', () => ({
      id: '0198f000-0000-7000-8000-000000000901',
    })),
  ];
}

function summary(world: World, report: DemoReport): ReportSummaryDto {
  const { id, kind, reason, reportedMemberId, resolution, createdAt } = report;
  return {
    id,
    kind,
    reason,
    state: resolution === 'None' ? 'Open' : 'Closed',
    reportedMember:
      reportedMemberId && !world.disabledIds.includes(reportedMemberId)
        ? cardOf(world, reportedMemberId)
        : null,
    createdAt,
  };
}

function targetOf(world: World, { kind, targetId }: DemoReport): ReportTargetDto | null {
  const nothing = { title: null, text: null, activityId: null, photoId: null };
  switch (kind) {
    case 'Activity': {
      const activity = world.activities.find(({ id }) => id === targetId);
      if (!activity) return null;
      const { id, title, description, hostId } = activity;
      const activityId = world.disabledIds.includes(hostId) ? null : id;
      return { ...nothing, title, text: description, activityId };
    }
    case 'Comment': {
      const comment = world.comments.find(({ id }) => id === targetId);
      if (!comment || comment.removedSequence !== null) return null;
      const { title, hostId } = world.activities.find(({ id }) => id === comment.activityId)!;
      const activityId = world.disabledIds.includes(hostId) ? null : comment.activityId;
      return { ...nothing, title, text: comment.body, activityId };
    }
    case 'Photo': {
      const owner = world.members.find(({ photos }) => photos.some(({ id }) => id === targetId));
      if (!owner) return null;
      return { ...nothing, photoId: world.disabledIds.includes(owner.id) ? null : targetId };
    }
    case 'Member':
      return { ...nothing, text: world.members.find(({ id }) => id === targetId)!.bio };
  }
}

function removeTarget(world: World, { targetId }: DemoReport): void {
  world.activities = world.activities.filter(({ id }) => id !== targetId);
  world.comments = world.comments.filter(({ id }) => id !== targetId);
  for (const member of world.members) {
    member.photos = member.photos.filter(({ id }) => id !== targetId);
  }
}
