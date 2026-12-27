import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type { World } from '../../mocks/handlers';
import { portrait } from '../../mocks/portrait';

export function photoMocks(_world: World): RequestHandler[] {
  return [
    http.get('*/api/photos/:id/:size', ({ params }) => {
      return new HttpResponse(portrait(String(params.id)), {
        headers: { 'Content-Type': 'image/svg+xml' },
      });
    }),
  ];
}
