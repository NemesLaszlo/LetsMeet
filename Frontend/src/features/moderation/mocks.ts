import type { RequestHandler } from 'msw';
import { http } from 'msw/http';
import type {
  ModerationGetSummaryData,
  ModerationGetSummaryResponses,
  ReportsCreateData,
  ReportsCreateResponses,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import type { World } from '../../mocks/handlers';

export function moderationMocks(world: World): RequestHandler[] {
  return [
    http.all('*/api/moderation/*', () =>
      world.user!.permissions.includes('Moderator')
        ? undefined
        : refuse(403, 'Forbidden', 'Only moderators can do this.'),
    ),
    answer<ModerationGetSummaryData, ModerationGetSummaryResponses>(
      'get',
      '/api/moderation/summary',
      () => ({ openReports: 3 }),
    ),
    answer<ReportsCreateData, ReportsCreateResponses>('post', '/api/reports', () => ({
      id: '0198f000-0000-7000-8000-000000000901',
    })),
  ];
}
