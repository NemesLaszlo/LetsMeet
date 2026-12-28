import type { RequestHandler } from 'msw';
import type {
  ActivitiesCancelData,
  ActivitiesCancelResponses,
  ActivitiesCreateData,
  ActivitiesCreateResponses,
  ActivitiesDeleteData,
  ActivitiesDeleteResponses,
  ActivitiesGetData,
  ActivitiesGetResponses,
  ActivitiesJoinData,
  ActivitiesJoinResponses,
  ActivitiesLeaveData,
  ActivitiesLeaveResponses,
  ActivitiesListAttendeesData,
  ActivitiesListAttendeesResponses,
  ActivitiesListData,
  ActivitiesListResponses,
  ActivitiesReactivateData,
  ActivitiesReactivateResponses,
  ActivitiesUpdateData,
  ActivitiesUpdateResponses,
  ActivityDto,
  ActivityListDto,
  ActivitySummaryDto,
  MemberActivitiesListData,
  MemberActivitiesListResponses,
  SaveActivityDto,
  TimeZonesListData,
  TimeZonesListResponses,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import { cardOf, isFollowing, pageOf, type World } from '../../mocks/world';
import { momentsOf } from '../../shared/activity/time';
import { activityId, type DemoActivity, demoTimeZones } from '../../mocks/demo/activities';

export function activityMocks(world: World): RequestHandler[] {
  const me = () => world.user!.id;
  const find = (id: string) => world.activities.find((one) => one.id === id);
  const start = (one: DemoActivity) => momentsOf(one.startsAtLocal, one.timeZone)[0]!;
  const goers = (one: DemoActivity) => [one.hostId, ...one.guestIds];

  function summary(one: DemoActivity): ActivitySummaryDto {
    return {
      id: one.id,
      title: one.title,
      excerpt: one.description.slice(0, 150),
      category: one.category,
      city: one.city,
      venue: one.venue,
      startsAt: start(one).toISOString(),
      timeZone: one.timeZone,
      canceled: one.canceled,
      host: cardOf(world, one.hostId),
      attendeeCount: goers(one).length,
      attendees: goers(one)
        .slice(0, 5)
        .map((id) => cardOf(world, id)),
      isGoing: goers(one).includes(me()),
      isHost: one.hostId === me(),
    };
  }

  function whole(one: DemoActivity): ActivityDto {
    return { ...summary(one), description: one.description, startsAtLocal: one.startsAtLocal };
  }

  /** The cursor is the number of the first item of the next part. That is enough here, where nothing changes the order. */
  function part(all: DemoActivity[], query: URLSearchParams): ActivityListDto {
    const from = Number(query.get('cursor') ?? 0);
    const end = from + Number(query.get('count') ?? 20);
    return {
      items: all.slice(from, end).map(summary),
      nextCursor: end < all.length ? String(end) : null,
    };
  }

  const byStart = (one: DemoActivity, other: DemoActivity) => +start(one) - +start(other);
  const gone = () => refuse(404, 'ActivityNotFound', 'This activity is no longer available.');

  /** What the server checks before a change, in its order. */
  function refusal(
    one: DemoActivity | undefined,
    { host = false, notCanceled = false, notStarted = true } = {},
  ) {
    if (!one) return gone();
    if (host && one.hostId !== me()) {
      return refuse(403, 'NotHost', 'Only the host can change this activity.');
    }
    if (notCanceled && one.canceled) {
      return refuse(409, 'ActivityCanceled', 'This activity is canceled.');
    }
    if (notStarted && +start(one) <= Date.now()) {
      return refuse(409, 'ActivityStarted', 'This activity has already started.');
    }
    return null;
  }

  function badTime({ startsAtLocal, timeZone }: SaveActivityDto) {
    const [moment] = momentsOf(startsAtLocal, timeZone);
    if (!moment) {
      return refuse(
        400,
        'InvalidLocalTime',
        'This time does not exist, because the clocks go forward.',
      );
    }
    if (+moment <= Date.now()) {
      return refuse(400, 'StartInPast', 'The start is in the past.');
    }
    return null;
  }

  const setCanceled = (id: string, canceled: boolean) => {
    const one = find(id);
    const refused = refusal(one, { host: true });
    if (refused) return refused;
    one!.canceled = canceled;
    return whole(one!);
  };

  return [
    answer<TimeZonesListData, TimeZonesListResponses>(
      'get',
      '/api/app/time-zones',
      () => demoTimeZones,
    ),
    answer<ActivitiesListData, ActivitiesListResponses>('get', '/api/activities', ({ query }) => {
      const from = new Date(query.get('from') ?? Date.now());
      const filter = query.get('filter') ?? 'All';
      const shown = world.activities
        .filter((one) => start(one) >= from)
        .filter(
          (one) =>
            filter === 'All' ||
            one.hostId === me() ||
            (filter === 'Going' && one.guestIds.includes(me())),
        );
      return part(shown.sort(byStart), query);
    }),
    answer<ActivitiesCreateData, ActivitiesCreateResponses>(
      'post',
      '/api/activities',
      async ({ body }) => {
        const saved = await body();
        const refused = badTime(saved);
        if (refused) return refused;
        const created = {
          ...saved,
          id: activityId(world.activities.length + 1),
          canceled: false,
          hostId: me(),
          guestIds: [],
        };
        world.activities.push(created);
        return whole(created);
      },
    ),
    answer<ActivitiesGetData, ActivitiesGetResponses>('get', '/api/activities/{id}', ({ path }) => {
      const one = find(path.id);
      return one ? whole(one) : gone();
    }),
    answer<ActivitiesUpdateData, ActivitiesUpdateResponses>(
      'put',
      '/api/activities/{id}',
      async ({ path, body }) => {
        const one = find(path.id);
        const saved = await body();
        const refused = refusal(one, { host: true, notCanceled: true }) ?? badTime(saved);
        if (refused) return refused;
        return whole(Object.assign(one!, saved));
      },
    ),
    answer<ActivitiesDeleteData, ActivitiesDeleteResponses>(
      'delete',
      '/api/activities/{id}',
      ({ path }) => {
        const one = find(path.id);
        const host = !world.user!.permissions.includes('Moderator');
        const refused = refusal(one, { host, notStarted: false });
        if (refused) return refused;
        world.activities.splice(world.activities.indexOf(one!), 1);
      },
    ),
    answer<ActivitiesCancelData, ActivitiesCancelResponses>(
      'post',
      '/api/activities/{id}/cancel',
      ({ path }) => setCanceled(path.id, true),
    ),
    answer<ActivitiesReactivateData, ActivitiesReactivateResponses>(
      'post',
      '/api/activities/{id}/reactivate',
      ({ path }) => setCanceled(path.id, false),
    ),
    answer<ActivitiesListAttendeesData, ActivitiesListAttendeesResponses>(
      'get',
      '/api/activities/{id}/attendees',
      ({ path, query }) => {
        const one = find(path.id);
        if (!one) return gone();
        const { items, ...page } = pageOf(goers(one), query);
        return {
          ...page,
          items: items.map((id) => ({
            ...cardOf(world, id),
            isHost: id === one.hostId,
            isFollowing: isFollowing(world, id),
          })),
        };
      },
    ),
    answer<ActivitiesJoinData, ActivitiesJoinResponses>(
      'put',
      '/api/activities/{id}/attendance',
      ({ path }) => {
        const one = find(path.id);
        const refused = refusal(one, { notCanceled: true });
        if (refused) return refused;
        if (!goers(one!).includes(me())) one!.guestIds.push(me());
      },
    ),
    answer<ActivitiesLeaveData, ActivitiesLeaveResponses>(
      'delete',
      '/api/activities/{id}/attendance',
      ({ path }) => {
        const one = find(path.id);
        const refused = refusal(one);
        if (refused) return refused;
        one!.guestIds = one!.guestIds.filter((id) => id !== me());
      },
    ),
    answer<MemberActivitiesListData, MemberActivitiesListResponses>(
      'get',
      '/api/members/{id}/activities',
      ({ path, query }) => {
        const kind = query.get('kind') ?? 'Upcoming';
        const all = world.activities
          .filter((one) => (kind === 'Hosting' ? [one.hostId] : goers(one)).includes(path.id))
          .filter((one) => kind === 'Hosting' || +start(one) > Date.now() === (kind === 'Upcoming'))
          .sort(byStart);
        return part(kind === 'Upcoming' ? all : all.reverse(), query);
      },
    ),
  ];
}
