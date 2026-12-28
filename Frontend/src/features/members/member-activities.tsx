import { SegmentedControl, Stack, VisuallyHidden } from '@mantine/core';
import { IconCalendarOff } from '@tabler/icons-react';
import { useSearchParams } from 'react-router';
import type { MemberActivityKind, MemberDto } from '../../api/generated';
import { memberActivitiesListInfiniteOptions } from '../../api/generated/@tanstack/react-query.gen';
import { ActivityList } from '../../shared/activity/activity-list';
import { byCursor, useParts } from '../../shared/list/parts';
import { StatePanel } from '../../shared/states/state-panel';

const kinds: MemberActivityKind[] = ['Upcoming', 'Past', 'Hosting'];

/** The activities that a member goes to, has been to, or hosts. Which of them is in the address. */
export function MemberActivities({ member, isOwn }: { member: MemberDto; isOwn: boolean }) {
  const [search, setSearch] = useSearchParams();
  const kind = kinds.find((name) => name === search.get('kind')) ?? 'Upcoming';
  const query = useParts(
    memberActivitiesListInfiniteOptions({ path: { id: member.id }, query: { kind } }),
    byCursor,
  );
  const who = isOwn ? 'You have' : `${member.displayName} has`;
  const empty: Record<MemberActivityKind, string> = {
    Upcoming: `${who} no plans at the moment.`,
    Past: `${who} not been to an activity yet.`,
    Hosting: `${who} not hosted an activity yet.`,
  };
  return (
    <Stack>
      {/* The cards have headings of the third level. */}
      <VisuallyHidden component="h2">Activities</VisuallyHidden>
      <SegmentedControl
        aria-label="Which activities"
        maw="24rem"
        value={kind}
        onChange={(next) =>
          setSearch({ tab: 'activities', kind: next }, { preventScrollReset: true })
        }
        data={kinds}
      />
      <ActivityList
        query={query}
        empty={
          <StatePanel icon={IconCalendarOff} title="No activities">
            {empty[kind]}
          </StatePanel>
        }
      />
    </Stack>
  );
}
