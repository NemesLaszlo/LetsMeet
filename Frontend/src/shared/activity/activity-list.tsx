import { Skeleton, Stack, Title } from '@mantine/core';
import type { ReactNode } from 'react';
import type { ActivityListDto, ActivitySummaryDto } from '../../api/generated';
import type { PartsQuery } from '../list/parts';
import { PartsView } from '../list/parts-view';
import { ActivityCard } from './activity-card';
import classes from './activity-list.module.css';
import { dayOf, longDay, nearDay, readerZone } from './time';

interface Props {
  query: PartsQuery<ActivityListDto>;
  /** A heading for each day of the reader. Otherwise the day is on every card. */
  byDay?: boolean;
  empty: ReactNode;
}

/** Activities that load in parts while the reader goes down. */
export function ActivityList({ query, byDay, empty }: Props) {
  return (
    <PartsView query={query} loading={<Loading />} empty={empty} more="More activities" endless>
      {(items: ActivitySummaryDto[]) =>
        byDay ? <Days items={items} /> : <Cards items={items} withDay />
      }
    </PartsView>
  );
}

function Days({ items }: { items: ActivitySummaryDto[] }) {
  const zone = readerZone();
  const days = new Map<string, ActivitySummaryDto[]>();
  for (const activity of items) {
    const day = dayOf(activity.startsAt, zone);
    days.set(day, [...(days.get(day) ?? []), activity]);
  }
  return (
    <Stack gap="lg">
      {[...days].map(([day, activities]) => {
        const near = nearDay(day, zone);
        return (
          <section key={day}>
            <Title order={2} size="h3" className={classes.day}>
              {near && <>{near}, </>}
              {longDay(activities[0]!.startsAt, zone)}
            </Title>
            <Cards items={activities} />
          </section>
        );
      })}
    </Stack>
  );
}

function Cards({ items, withDay }: { items: ActivitySummaryDto[]; withDay?: boolean }) {
  return (
    <ul className={classes.cards}>
      {items.map((activity) => (
        <li key={activity.id}>
          <ActivityCard activity={activity} withDay={withDay} />
        </li>
      ))}
    </ul>
  );
}

function Loading() {
  return (
    <Stack gap="sm">
      <Skeleton height={24} width="60%" />
      <Skeleton height={142} />
      <Skeleton height={142} />
      <Skeleton height={142} />
    </Stack>
  );
}
