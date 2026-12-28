import { Button } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { followsFollow, followsUnfollow } from '../../api/generated';
import { reload } from '../../api/reload';
import { useUser } from '../session/user-context';
import { useSwitch } from '../use-switch';

interface Props {
  member: { id: string; displayName: string };
  isFollowing: boolean;
}

/** Follows a member or stops it. Nobody can follow themselves. */
export function FollowButton({ member, isFollowing }: Props) {
  const user = useUser();
  const client = useQueryClient();
  const { isOn, toggle } = useSwitch(isFollowing, async (follow) => {
    await (follow ? followsFollow : followsUnfollow)({ path: { id: member.id } });
    await reload(
      client,
      'membersGet',
      'membersGetOwn',
      'followsListFollowers',
      'followsListFollowing',
      'activitiesListAttendees',
    );
  });

  if (member.id === user.id) return null;
  const label = isOn ? 'Unfollow' : 'Follow';
  return (
    <Button
      variant={isOn ? 'default' : 'light'}
      onClick={toggle}
      aria-label={`${label} ${member.displayName}`}
    >
      {label}
    </Button>
  );
}
