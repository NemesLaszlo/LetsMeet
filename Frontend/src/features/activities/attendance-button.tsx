import { Button, Text } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { activitiesJoin, activitiesLeave, type ActivityDto } from '../../api/generated';
import { reload } from '../../api/reload';
import { useSwitch } from '../../shared/use-switch';
import classes from './facts.module.css';

interface Props {
  activity: ActivityDto;
}

/** Joins the activity or leaves it. */
export function AttendanceButton({ activity: { id, isGoing } }: Props) {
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
