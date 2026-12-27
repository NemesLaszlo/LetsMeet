import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type { World } from '../../mocks/handlers';

export function memberMocks(world: World): RequestHandler[] {
  return [
    http.get('*/api/members/me', () => {
      const { id, userName, displayName, mainPhotoId } = world.user!;
      return HttpResponse.json({ id, userName, displayName, mainPhotoId });
    }),
  ];
}
