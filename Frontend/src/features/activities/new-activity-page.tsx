import { Paper } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { activitiesCreate } from '../../api/generated';
import { reload } from '../../api/reload';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { toasts } from '../../shared/toasts';
import { useNavigateFromHere } from '../../shared/use-navigate-from-here';
import { ActivityForm } from './activity-form';
import classes from './form.module.css';

export function Component() {
  const client = useQueryClient();
  const navigate = useNavigateFromHere();
  return (
    <Page title="New activity">
      <Paper p={{ base: 'md', sm: 'lg' }} className={classes.form}>
        <ActivityForm
          submitLabel="Create activity"
          back={paths.activities}
          save={async (activity) => {
            const { data } = await activitiesCreate({ body: activity });
            void reload(client, 'activitiesList', 'memberActivitiesList');
            await navigate(paths.activity(data!.id));
            toasts.done('Your activity is in the list. Others can join now.');
          }}
        />
      </Paper>
    </Page>
  );
}
