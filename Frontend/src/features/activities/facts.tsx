import { Anchor, Button, Group, Paper, Text } from '@mantine/core';
import { IconCalendarEvent, type Icon, IconMapPin, IconTag, IconUser } from '@tabler/icons-react';
import { useQueryClient } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import {
  activitiesCancel,
  activitiesDelete,
  activitiesJoin,
  activitiesLeave,
  activitiesReactivate,
  type ActivityDto,
} from '../../api/generated';
import { reload } from '../../api/reload';
import {
  clock,
  isKnownZone,
  longDay,
  momentsOf,
  readerZone,
  timeAtPlace,
} from '../../shared/activity/time';
import { Badge } from '../../shared/badge';
import { confirm } from '../../shared/confirm';
import { paths } from '../../shared/paths';
import { ReportButton } from '../../shared/report-dialog';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';
import { useNow } from '../../shared/use-now';
import { useSwitch } from '../../shared/use-switch';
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

/** Only what the server allows now: nothing but deleting changes an activity that has started. */
function Actions({ activity, isOpen }: Props & { isOpen: boolean }) {
  const { id, title, canceled, isHost } = activity;
  const user = useUser();
  const canDelete = isHost || hasPermission(user, 'Moderator');
  return (
    <>
      {!isHost && isOpen && !canceled && <Attendance activity={activity} />}
      <Group gap="xs" className={classes.actions}>
        {isHost && isOpen && !canceled && (
          <Button component={Link} to={paths.editActivity(id)} variant="default">
            Edit
          </Button>
        )}
        {isHost && isOpen && <Cancellation activity={activity} />}
        {!isHost && <ReportButton kind="Activity" targetId={id} name={`“${title}”`} />}
        {canDelete && <Delete activity={activity} />}
      </Group>
    </>
  );
}

function Attendance({ activity: { id, isGoing } }: Props) {
  const client = useQueryClient();
  const reloadAll = () =>
    reload(
      client,
      'activitiesGet',
      'activitiesList',
      'activitiesListAttendees',
      'memberActivitiesList',
    );
  const { isOn, toggle } = useSwitch(isGoing, async (go) => {
    try {
      await (go ? activitiesJoin : activitiesLeave)({ path: { id } });
    } catch (error) {
      // It may have been canceled or deleted in the meantime, and the page should say so.
      void reloadAll();
      throw error;
    }
    await reloadAll();
  });
  return (
    <div className={classes.attendance}>
      <Text role="status">{isOn && 'You are going.'}</Text>
      <Button variant={isOn ? 'default' : 'filled'} fullWidth onClick={toggle}>
        {isOn ? 'Leave' : 'Join'}
      </Button>
    </div>
  );
}

function Cancellation({ activity: { id, title, canceled } }: Props) {
  const client = useQueryClient();
  const { run, busy } = useAction(async () => {
    const sure =
      canceled ||
      (await confirm({
        title: `Cancel “${title}”?`,
        text: 'It stays in the list, marked as canceled. You can take this back until it starts.',
        confirm: 'Cancel activity',
        cancel: 'Keep it',
        danger: true,
      }));
    if (!sure) return;
    try {
      await (canceled ? activitiesReactivate : activitiesCancel)({ path: { id } });
      toasts.done(canceled ? 'The activity takes place again.' : 'The activity is canceled.');
    } finally {
      await reload(client, 'activitiesGet', 'activitiesList', 'memberActivitiesList');
    }
  });
  return (
    <Button variant="default" onClick={() => void run()} aria-disabled={busy}>
      {canceled ? 'Reactivate' : 'Cancel activity'}
    </Button>
  );
}

function Delete({ activity: { id, title } }: Props) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const { run, busy } = useAction(async () => {
    const sure = await confirm({
      title: `Delete “${title}”?`,
      text: 'The activity and its comments are gone for good. This cannot be undone.',
      confirm: 'Delete activity',
      danger: true,
    });
    if (!sure) return;
    await activitiesDelete({ path: { id } });
    // Away from the page first, or it would say for a moment that the activity is not there.
    await navigate(paths.activities);
    toasts.done('The activity is deleted.');
    await reload(client, 'activitiesGet', 'activitiesList', 'memberActivitiesList');
  });
  return (
    <Button variant="subtle" color="red" onClick={() => void run()} aria-disabled={busy}>
      Delete
    </Button>
  );
}
