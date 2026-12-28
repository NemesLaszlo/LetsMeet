import { Button, Group } from '@mantine/core';
import { Link } from 'react-router';
import type { ActivityDto } from '../../api/generated';
import { paths } from '../../shared/paths';
import { ReportButton } from '../../shared/report-dialog';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { AttendanceButton } from './attendance-button';
import { CancelButton } from './cancel-button';
import { DeleteButton } from './delete-button';
import classes from './facts.module.css';

interface Props {
  activity: ActivityDto;
  /** It has not started yet. */
  isOpen: boolean;
}

/** Only what the server allows now: nothing but deleting changes an activity that has started. */
export function Actions({ activity, isOpen }: Props) {
  const { id, title, canceled, isHost } = activity;
  const user = useUser();
  const canDelete = isHost || hasPermission(user, 'Moderator');
  return (
    <>
      {!isHost && isOpen && !canceled && <AttendanceButton activity={activity} />}
      <Group gap="xs" className={classes.actions}>
        {isHost && isOpen && !canceled && (
          <Button component={Link} to={paths.editActivity(id)} variant="default">
            Edit
          </Button>
        )}
        {isHost && isOpen && <CancelButton activity={activity} />}
        {!isHost && <ReportButton kind="Activity" targetId={id} name={`“${title}”`} />}
        {canDelete && <DeleteButton activity={activity} />}
      </Group>
    </>
  );
}
