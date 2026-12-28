import type { RequestHandler } from 'msw';
import type {
  FollowsFollowData,
  FollowsFollowResponses,
  FollowsUnfollowData,
  FollowsUnfollowResponses,
  MembersGetOwnData,
  MembersGetOwnResponses,
} from '../../api/generated';
import { answer } from '../../mocks/answers';
import type { World } from '../../mocks/handlers';

export function memberMocks(world: World): RequestHandler[] {
  return [
    answer<MembersGetOwnData, MembersGetOwnResponses>('get', '/api/members/me', () => {
      const { id, userName, displayName, mainPhotoId } = world.user!;
      return {
        id,
        userName,
        displayName,
        mainPhotoId,
        bio: '',
        photos: [],
        followerCount: 0,
        followingCount: 0,
        isFollowing: false,
        notifyByEmail: true,
      };
    }),
    answer<FollowsFollowData, FollowsFollowResponses>(
      'put',
      '/api/members/{id}/follow',
      () => undefined,
    ),
    answer<FollowsUnfollowData, FollowsUnfollowResponses>(
      'delete',
      '/api/members/{id}/follow',
      () => undefined,
    ),
  ];
}
