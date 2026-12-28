import { Button } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { activitiesCancel, activitiesReactivate, type ActivityDto } from '../../api/generated';
import { reload } from '../../api/reload';
import { confirm } from '../../shared/confirm';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';

interface Props {
  activity: ActivityDto;
}

/** Cancels the activity, or takes that back. */
export function CancelButton({ activity: { id, title, canceled } }: Props) {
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
