import { Skeleton, Stack } from '@mantine/core';
import type { ReactNode } from 'react';
import type { FollowedMemberDto } from '../../api/generated';
import type { PartsQuery } from '../list/parts';
import { PartsView } from '../list/parts-view';
import { FollowButton } from './follow-button';
import { MemberCard } from './member-card';
import classes from './member-list.module.css';

/** Those who go to an activity also say who is the host. */
type ListedMember = FollowedMemberDto & { isHost?: boolean };

interface Props {
  /** What the list is, for people who do not see the heading next to it. */
  label: string;
  query: PartsQuery<{ items: ListedMember[] }>;
  empty?: ReactNode;
}

/** Members that load in parts, each with a button to follow. */
export function MemberList({ label, query, empty }: Props) {
  return (
    <PartsView query={query} loading={<Loading />} empty={empty} more="More people">
      {(items: ListedMember[]) => (
        <ul className={classes.list} aria-label={label}>
          {items.map((member) => (
            <li key={member.id}>
              <MemberCard
                member={member}
                note={member.isHost ? 'Host' : undefined}
                action={<FollowButton member={member} isFollowing={member.isFollowing} />}
              />
            </li>
          ))}
        </ul>
      )}
    </PartsView>
  );
}

function Loading() {
  return (
    <Stack gap="sm">
      <Skeleton height={44} />
      <Skeleton height={44} />
      <Skeleton height={44} />
    </Stack>
  );
}
