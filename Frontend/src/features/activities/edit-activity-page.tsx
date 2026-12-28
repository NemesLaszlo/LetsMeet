import { Button, Paper, Skeleton } from '@mantine/core';
import { IconPencilOff } from '@tabler/icons-react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { activitiesUpdate, type ActivityDto } from '../../api/generated';
import { activitiesGetOptions } from '../../api/generated/@tanstack/react-query.gen';
import { reload } from '../../api/reload';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { QueryView } from '../../shared/states/query-view';
import { StatePanel } from '../../shared/states/state-panel';
import { toasts } from '../../shared/toasts';
import { useNavigateFromHere } from '../../shared/use-navigate-from-here';
import { ActivityForm } from './activity-form';
import classes from './form.module.css';

export function Component() {
  const { id } = useParams() as { id: string };
  // The form begins with what is loaded now. What an earlier page has kept may be from before a change in another tab.
  const kept = useQuery({ ...activitiesGetOptions({ path: { id } }), refetchOnMount: 'always' });
  const query = { ...kept, data: kept.isFetchedAfterMount ? kept.data : undefined };
  return (
    <Page title="Edit activity">
      <QueryView query={query} loading={<Skeleton height={560} className={classes.form} />}>
        {(activity) => <Edit activity={activity} />}
      </QueryView>
    </Page>
  );
}

function Edit({ activity }: { activity: ActivityDto }) {
  const { id } = activity;
  const client = useQueryClient();
  const navigate = useNavigateFromHere();
  // Only at the beginning. What somebody has typed must not go away, and the server refuses it with a reason.
  const [obstacle] = useState(() => obstacleOf(activity));
  if (obstacle) {
    return (
      <StatePanel
        icon={IconPencilOff}
        title="This activity cannot be changed"
        action={
          <Button component={Link} to={paths.activity(id)} variant="default">
            Back to the activity
          </Button>
        }
      >
        {obstacle}
      </StatePanel>
    );
  }
  return (
    <Paper p={{ base: 'md', sm: 'lg' }} className={classes.form}>
      <ActivityForm
        activity={activity}
        submitLabel="Save"
        back={paths.activity(id)}
        save={async (changed) => {
          await activitiesUpdate({ path: { id }, body: changed });
          await reload(client, 'activitiesGet', 'activitiesList', 'memberActivitiesList');
          await navigate(paths.activity(id));
          toasts.done('Your changes are saved.');
        }}
      />
    </Paper>
  );
}

/** The rules of the server, so that nobody fills in a form that it refuses. */
function obstacleOf({ isHost, canceled, startsAt }: ActivityDto): string | null {
  if (!isHost) return 'Only the host can change it.';
  if (Date.parse(startsAt) <= Date.now()) return 'It has already started.';
  if (canceled) return 'It is canceled. Reactivate it first.';
  return null;
}
