import type { RequestHandler } from 'msw';
import type { World } from '../../mocks/world';

export function adminMocks(_world: World): RequestHandler[] {
  return [];
}
