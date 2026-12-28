import { Button, Text } from '@mantine/core';
import { IconMessage2 } from '@tabler/icons-react';
import { Link } from 'react-router';
import type { MemberDto } from '../../api/generated';
import { paths } from '../../shared/paths';
import { StatePanel } from '../../shared/states/state-panel';
import classes from './member-page.module.css';

interface Props {
  member: MemberDto;
  isOwn: boolean;
}

export function About({ member: { displayName, bio }, isOwn }: Props) {
  if (bio) return <Text className={classes.bio}>{bio}</Text>;
  return (
    <StatePanel
      icon={IconMessage2}
      title={isOwn ? 'Say something about yourself' : 'Nothing here yet'}
      action={
        isOwn && (
          <Button component={Link} to={paths.account} variant="default">
            Edit profile
          </Button>
        )
      }
    >
      {isOwn
        ? 'A few words help others to know who they are going to meet.'
        : `${displayName} has not written anything.`}
    </StatePanel>
  );
}
