import { Button } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { activitiesDelete, type ActivityDto } from '../../api/generated';
import { reload } from '../../api/reload';
import { confirm } from '../../shared/confirm';
import { paths } from '../../shared/paths';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';
import { useNavigateFromHere } from '../../shared/use-navigate-from-here';

interface Props {
  activity: ActivityDto;
}

/** Deletes the activity with its comments. */
export function DeleteButton({ activity: { id, title } }: Props) {
  const client = useQueryClient();
  const navigate = useNavigateFromHere();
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
