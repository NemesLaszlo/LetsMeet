import type { RequestHandler } from 'msw';
import { HttpResponse } from 'msw/http';
import type { OwnDataExportData, OwnDataExportResponses } from '../../../api/generated';
import { answer, refuse } from '../../../mocks/answers';
import type { World } from '../../../mocks/world';

/** The smallest file that every program opens as a ZIP: one without entries. */
export const emptyZip = Uint8Array.from([0x50, 0x4b, 5, 6, ...Array<number>(18).fill(0)]);

export function ownAccountMocks(world: World): RequestHandler[] {
  return [
    answer<OwnDataExportData, OwnDataExportResponses>('get', '/api/members/me/export', () =>
      world.user
        ? HttpResponse.arrayBuffer(emptyZip.buffer, {
            headers: { 'Content-Type': 'application/zip' },
          })
        : refuse(401, 'LoginRequired', 'Please sign in.'),
    ),
  ];
}
