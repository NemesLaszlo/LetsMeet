import { IconUsers } from '@tabler/icons-react';
import type { MemberDto } from '../../api/generated';
import { followsListFollowingInfiniteOptions } from '../../api/generated/@tanstack/react-query.gen';
import { byOffset, useParts } from '../../shared/list/parts';
import { MemberList } from '../../shared/member/member-list';
import { StatePanel } from '../../shared/states/state-panel';

interface Props {
  member: MemberDto;
  isOwn: boolean;
}

export function Following({ member: { id, displayName }, isOwn }: Props) {
  const query = useParts(followsListFollowingInfiniteOptions({ path: { id } }), byOffset);
  return (
    <MemberList
      label="Following"
      query={query}
      empty={
        <StatePanel icon={IconUsers} title="Not following anybody yet">
          {isOwn ? 'People whom you follow' : `People whom ${displayName} follows`} are listed here.
        </StatePanel>
      }
    />
  );
}
