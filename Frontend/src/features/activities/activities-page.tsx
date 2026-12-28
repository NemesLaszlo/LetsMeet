import { Button, SegmentedControl } from '@mantine/core';
import { IconCalendarOff } from '@tabler/icons-react';
import { Link } from 'react-router';
import type { ActivityFilter } from '../../api/generated';
import { activitiesListInfiniteOptions } from '../../api/generated/@tanstack/react-query.gen';
import { ActivityList } from '../../shared/activity/activity-list';
import { readerZone, startOfDay } from '../../shared/activity/time';
import { byCursor, useParts } from '../../shared/list/parts';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { StatePanel } from '../../shared/states/state-panel';
import classes from './activities-page.module.css';
import { DayFilter } from './day-filter';
import { filterNames, useFilter } from './filter';

export function Component() {
  const [{ show, from }, change] = useFilter();
  const query = useParts(
    activitiesListInfiniteOptions({
      query: {
        filter: show,
        from: from ? startOfDay(from, readerZone()).toISOString() : undefined,
      },
    }),
    byCursor,
  );
  return (
    <Page title="Activities">
      <div className={classes.layout}>
        <div className={classes.choices}>
          <SegmentedControl
            className={classes.filter}
            aria-label="Which activities"
            value={show}
            onChange={(value) => change({ show: value })}
            data={Object.entries(filterNames).map(([value, label]) => ({
              value: value as ActivityFilter,
              label,
            }))}
          />
          <DayFilter day={from} onChange={(day) => change({ from: day })} />
        </div>
        <div className={classes.list}>
          <ActivityList
            query={query}
            byDay
            empty={
              <Empty
                show={show}
                hasDay={from !== null}
                showAll={() => change({ show: 'All', from: null })}
              />
            }
          />
        </div>
      </div>
    </Page>
  );
}

interface EmptyProps {
  show: ActivityFilter;
  hasDay: boolean;
  showAll: () => void;
}

/** Says why there is nothing, and what to do about it. */
function Empty({ show, hasDay, showAll }: EmptyProps) {
  const all = (
    <Button variant="default" onClick={showAll}>
      Show all activities
    </Button>
  );
  if (hasDay) {
    return (
      <StatePanel icon={IconCalendarOff} title="Nothing from this day on" action={all}>
        Pick an earlier day, or look at everything that is coming up.
      </StatePanel>
    );
  }
  if (show === 'Going') {
    return (
      <StatePanel icon={IconCalendarOff} title="You have no plans yet" action={all}>
        Activities that you join are listed here.
      </StatePanel>
    );
  }
  return (
    <StatePanel
      icon={IconCalendarOff}
      title={show === 'Hosting' ? 'You are not hosting anything' : 'Nothing is coming up'}
      action={
        <Button component={Link} to={paths.newActivity} variant="default">
          Plan an activity
        </Button>
      }
    >
      Pick a place and a time, and others can join.
    </StatePanel>
  );
}
