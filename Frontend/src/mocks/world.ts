import type { MemberCardDto } from '../api/generated';
import { demoActivities, type DemoActivity } from './demo/activities';
import { type DemoComment, demoComments } from './demo/comments';
import { demoFollows, demoMembers, type DemoMember } from './demo/members';
import { type DemoReport, demoReports } from './demo/reports';
import { Hub } from './hub';
import { people, type Person } from './people';
import { holding } from './permissions';
import type { Scenario } from './scenario';

/** What the stand-in remembers between two requests. */
export interface World {
  scenario: Scenario;
  user: Person | null;
  members: DemoMember[];
  /** Who follows whom. */
  follows: { follower: string; followed: string }[];
  activities: DemoActivity[];
  comments: DemoComment[];
  reports: DemoReport[];
  /** Members whose account is disabled. Only moderators still see what they have written. */
  disabledIds: string[];
  /** The open pages that hear about new comments. */
  hub: Hub;
}

export function createWorld(scenario: Scenario): World {
  const person = people.find(({ userName }) => userName === scenario.user) ?? null;
  const activities = demoActivities();
  return {
    scenario,
    user: person && scenario.holds ? { ...person, permissions: holding(scenario.holds) } : person,
    members: demoMembers(),
    follows: demoFollows(),
    activities,
    comments: demoComments(),
    reports: demoReports(),
    disabledIds: [],
    hub: new Hub((activityId) => activities.some(({ id }) => id === activityId)),
  };
}

/** What everybody sees of a member. */
export function cardOf(world: World, memberId: string): MemberCardDto {
  const { id, userName, displayName, mainPhotoId } = world.members.find(
    ({ id }) => id === memberId,
  )!;
  return { id, userName, displayName, mainPhotoId };
}

export function isFollowing(world: World, memberId: string): boolean {
  return world.follows.some(
    ({ follower, followed }) => follower === world.user!.id && followed === memberId,
  );
}

/** One page of a list, as every list of the server that counts its items. */
export function pageOf<T>(all: T[], query: URLSearchParams) {
  const offset = Number(query.get('offset') ?? 0);
  const count = Number(query.get('count') ?? 20);
  return { offset, count, totalItemCount: all.length, items: all.slice(offset, offset + count) };
}
