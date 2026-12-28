import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import { refuse } from '../../mocks/answers';
import type { World } from '../../mocks/handlers';

export function moderationMocks(world: World): RequestHandler[] {
  return [
    http.all('*/api/moderation/*', () =>
      world.user!.permissions.includes('Moderator')
        ? undefined
        : refuse(403, 'NotAllowed', 'Only moderators can do this.'),
    ),
    http.get('*/api/moderation/summary', () => HttpResponse.json({ openReports: 3 })),
  ];
}
