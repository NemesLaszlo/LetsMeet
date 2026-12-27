import type { RequestHandler } from 'msw';
import type { World } from '../../mocks/handlers';

export function adminMocks(_world: World): RequestHandler[] {
  return [];
}
