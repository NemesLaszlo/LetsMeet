import { Anchor, Paper, Text } from '@mantine/core';
import { IconCalendarEvent, type Icon, IconMapPin, IconTag, IconUser } from '@tabler/icons-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router';
import type { ActivityDto } from '../../api/generated';
import {
  clock,
  isKnownZone,
  longDay,
  momentsOf,
  readerZone,
  timeAtPlace,
} from '../../shared/activity/time';
import { Badge } from '../../shared/badge';
import { paths } from '../../shared/paths';
import { useNow } from '../../shared/use-now';
import { Actions } from './actions';
import classes from './facts.module.css';

interface Props {
  activity: ActivityDto;
}

/** When, where and with whom, and what the reader can do. */
export function Facts({ activity }: Props) {
  const { startsAt, startsAtLocal, timeZone, canceled, venue, city, host, isHost } = activity;
  const zone = readerZone();
  const atPlace = timeAtPlace(startsAt, timeZone, zone);
  const comesTwice = isKnownZone(timeZone) && momentsOf(startsAtLocal, timeZone).length > 1;
  const hasStarted = Date.parse(startsAt) <= useNow();
  return (
    <Paper component="section" aria-label="When and where" p="md" className={classes.facts}>
      {canceled && (
        <div>
          <Badge tone="danger">Canceled</Badge>
        </div>
      )}
      <Fact icon={IconCalendarEvent}>
        <time dateTime={startsAt}>
          <Text span fw={600}>
            {longDay(startsAt, zone)}
          </Text>
          <br />
          {clock(startsAt, zone)}
        </time>
        {atPlace && <Text c="dimmed">{atPlace}</Text>}
        {comesTwice && (
          <Text c="dimmed">The clocks go back that night. This is the first of the two times.</Text>
        )}
      </Fact>
      <Fact icon={IconMapPin}>
        <Text fw={600}>{venue}</Text>
        {city}
      </Fact>
      <Fact icon={IconUser}>
        Hosted by{' '}
        {isHost ? (
          'you'
        ) : (
          <Anchor component={Link} to={paths.member(host.id)}>
            {host.displayName}
          </Anchor>
        )}
      </Fact>
      <Fact icon={IconTag}>{activity.category}</Fact>
      {hasStarted && <Text c="dimmed">This activity has already started.</Text>}
      <Actions activity={activity} isOpen={!hasStarted} />
    </Paper>
  );
}

function Fact({ icon: Icon, children }: { icon: Icon; children: ReactNode }) {
  return (
    <div className={classes.fact}>
      <Icon size={20} stroke={1.5} className={classes.icon} aria-hidden />
      <div>{children}</div>
    </div>
  );
}
