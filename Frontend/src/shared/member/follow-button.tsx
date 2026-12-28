import { Button } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { followsFollow, followsUnfollow } from '../../api/generated';
import { reload } from '../../api/reload';
import { useUser } from '../session/user-context';
import { useAction } from '../use-action';

interface Props {
  member: { id: string; displayName: string };
  isFollowing: boolean;
}

/** Follows a member or stops it. It changes at once, and changes back when the server refuses. Nobody can follow themselves. */
export function FollowButton({ member, isFollowing }: Props) {
  const user = useUser();
  const client = useQueryClient();
  /** What the person has just asked for, until the lists are loaded again. */
  const [wanted, setWanted] = useState<boolean>();
  const follows = wanted ?? isFollowing;

  const change = useAction(async () => {
    setWanted(!follows);
    try {
      await (follows ? followsUnfollow : followsFollow)({ path: { id: member.id } });
      await reload(
        client,
        'membersGet',
        'membersGetOwn',
        'followsListFollowers',
        'followsListFollowing',
        'activitiesListAttendees',
      );
    } finally {
      setWanted(undefined);
    }
  });

  if (member.id === user.id) return null;
  const label = follows ? 'Unfollow' : 'Follow';
  return (
    <Button
      variant={follows ? 'default' : 'light'}
      onClick={() => void change.run()}
      aria-label={`${label} ${member.displayName}`}
    >
      {label}
    </Button>
  );
}
