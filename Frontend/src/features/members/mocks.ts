import type { RequestHandler } from 'msw';
import type {
  FollowsFollowData,
  FollowsFollowResponses,
  FollowsListFollowersData,
  FollowsListFollowersResponses,
  FollowsListFollowingData,
  FollowsListFollowingResponses,
  FollowsUnfollowData,
  FollowsUnfollowResponses,
  MemberDto,
  MembersGetData,
  MembersGetOwnData,
  MembersGetOwnResponses,
  MembersGetResponses,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import type { DemoMember } from '../../mocks/demo/members';
import { cardOf, isFollowing, pageOf, type World } from '../../mocks/world';

export function memberMocks(world: World): RequestHandler[] {
  const me = () => world.user!.id;
  const find = (id: string) => world.members.find((one) => one.id === id);
  const gone = () => refuse(404, 'MemberNotFound', 'This member is no longer here.');
  const followersOf = (id: string) =>
    world.follows.filter(({ followed }) => followed === id).map(({ follower }) => follower);
  const followedBy = (id: string) =>
    world.follows.filter(({ follower }) => follower === id).map(({ followed }) => followed);
  const drop = (id: string) => {
    world.follows = world.follows.filter(
      ({ follower, followed }) => follower !== me() || followed !== id,
    );
  };

  function whole(one: DemoMember): MemberDto {
    return {
      ...cardOf(world, one.id),
      bio: one.bio,
      photos: one.photos,
      followerCount: followersOf(one.id).length,
      followingCount: followedBy(one.id).length,
      isFollowing: isFollowing(world, one.id),
    };
  }

  function page(ids: string[], query: URLSearchParams) {
    const { items, ...rest } = pageOf(ids, query);
    return {
      ...rest,
      items: items.map((id) => ({ ...cardOf(world, id), isFollowing: isFollowing(world, id) })),
    };
  }

  return [
    answer<MembersGetOwnData, MembersGetOwnResponses>('get', '/api/members/me', () => {
      const own = find(me())!;
      return { ...whole(own), notifyByEmail: own.notifyByEmail };
    }),
    answer<MembersGetData, MembersGetResponses>('get', '/api/members/{id}', ({ path }) => {
      const one = find(path.id);
      return one ? whole(one) : gone();
    }),
    answer<FollowsListFollowersData, FollowsListFollowersResponses>(
      'get',
      '/api/members/{id}/followers',
      ({ path, query }) => (find(path.id) ? page(followersOf(path.id), query) : gone()),
    ),
    answer<FollowsListFollowingData, FollowsListFollowingResponses>(
      'get',
      '/api/members/{id}/following',
      ({ path, query }) => (find(path.id) ? page(followedBy(path.id), query) : gone()),
    ),
    answer<FollowsFollowData, FollowsFollowResponses>(
      'put',
      '/api/members/{id}/follow',
      ({ path }) => {
        if (!find(path.id)) return gone();
        drop(path.id);
        // The newest is the first one in both lists.
        world.follows.unshift({ follower: me(), followed: path.id });
      },
    ),
    answer<FollowsUnfollowData, FollowsUnfollowResponses>(
      'delete',
      '/api/members/{id}/follow',
      ({ path }) => drop(path.id),
    ),
  ];
}
