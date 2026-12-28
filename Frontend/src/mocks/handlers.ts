import { delay, type RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import { accountMocks } from '../features/account/mocks';
import { ownAccountMocks } from '../features/account/own/mocks';
import { activityMocks } from '../features/activities/mocks';
import { adminMocks } from '../features/admin/mocks';
import { userMocks } from '../features/admin/users/mocks';
import { commentMocks } from '../features/comments/mocks';
import { memberMocks } from '../features/members/mocks';
import { moderationMocks } from '../features/moderation/mocks';
import { photoMocks } from '../features/photos/mocks';
import { refuse } from './answers';
import { people, type Person } from './people';
import { holding } from './permissions';
import type { Scenario } from './scenario';

/** What the stand-in remembers between two requests. */
export interface World {
  scenario: Scenario;
  user: Person | null;
}

/**
 * The stand-in for the server, one for each test. The unit tests, the browser tests and `npm run dev:mocks` use the same one. Nothing of it
 * is in the build. Each feature has its answers in its own `mocks.ts`.
 */
export function createHandlers(scenario: Scenario = {}): RequestHandler[] {
  const person = people.find(({ userName }) => userName === scenario.user) ?? null;
  const world: World = {
    scenario,
    user: person && scenario.holds ? { ...person, permissions: holding(scenario.holds) } : person,
  };
  return [
    ...(scenario.broken ?? []).map(({ path, how }) =>
      http.all(`*${path}*`, async () => {
        if (how === 'hang') await delay('infinite');
        if (typeof how !== 'number') return HttpResponse.error();
        return refuse(how, 'Unexpected', 'This is a test.');
      }),
    ),
    ...accountMocks(world),
    // Everything below needs a signed-in user.
    http.all('*/api/*', () =>
      world.user ? undefined : refuse(401, 'LoginRequired', 'Please sign in.'),
    ),
    ...memberMocks(world),
    ...photoMocks(world),
    ...moderationMocks(world),
    ...ownAccountMocks(world),
    ...commentMocks(world),
    ...activityMocks(world),
    ...userMocks(world),
    ...adminMocks(world),
    http.all('*/api/*', () => refuse(404, 'NotFound', 'There is nothing at this address.')),
  ];
}
