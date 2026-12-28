import { IconUsers } from '@tabler/icons-react';
import type { MemberDto } from '../../api/generated';
import { followsListFollowersInfiniteOptions } from '../../api/generated/@tanstack/react-query.gen';
import { byOffset, useParts } from '../../shared/list/parts';
import { MemberList } from '../../shared/member/member-list';
import { StatePanel } from '../../shared/states/state-panel';

interface Props {
  member: MemberDto;
  isOwn: boolean;
}

export function Followers({ member: { id, displayName }, isOwn }: Props) {
  const query = useParts(followsListFollowersInfiniteOptions({ path: { id } }), byOffset);
  return (
    <MemberList
      label="Followers"
      query={query}
      empty={
        <StatePanel icon={IconUsers} title="No followers yet">
          {isOwn ? 'People who follow you' : `People who follow ${displayName}`} are listed here.
        </StatePanel>
      }
    />
  );
}
