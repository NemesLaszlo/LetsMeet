import { ActionIcon, Button, Group, Stack } from '@mantine/core';
import { IconChevronLeft, IconChevronRight } from '@tabler/icons-react';
import { useQueryClient } from '@tanstack/react-query';
import { type MemberDto, photosDelete, photosSetMain } from '../../api/generated';
import { confirm } from '../../shared/confirm';
import { Dialog } from '../../shared/dialog';
import { ReportButton } from '../../shared/report-dialog';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';
import classes from './photos.module.css';
import { Picture } from './picture';
import { reloadPhotos } from './reload-photos';

interface Props {
  member: MemberDto;
  /** The id of the photo that is shown large. */
  opened: string | null;
  onChange: (id: string | null) => void;
  /** Runs before the photo at this place disappears from the list. */
  onDelete: (index: number) => void;
}

/** One photo large, with the way to the next one and what the reader can do with it. */
export function PhotoDialog({ member, opened, onChange, onDelete }: Props) {
  const index = member.photos.findIndex(({ id }) => id === opened);
  return (
    <Dialog
      title={index < 0 ? 'Photo' : `Photo ${index + 1} of ${member.photos.length}`}
      size="lg"
      opened={index >= 0}
      onClose={() => onChange(null)}
    >
      {index >= 0 && <Content {...{ member, index, onChange, onDelete }} />}
    </Dialog>
  );
}

function Content({ member, index, onChange, onDelete }: Omit<Props, 'opened'> & { index: number }) {
  const { photos, displayName } = member;
  const { id, isMain } = photos[index]!;
  const user = useUser();
  const client = useQueryClient();
  const isOwn = user.id === member.id;

  /** Loads the photos again also when the server refuses: then somebody else has probably deleted this one. */
  const change = (request: Promise<unknown>) => request.finally(() => reloadPhotos(client));
  const setMain = useAction(async () => {
    await change(photosSetMain({ path: { id } }));
    toasts.done('This is your main photo now.');
  });
  const remove = useAction(async () => {
    // Two dialogs over each other would fight for the focus.
    onChange(null);
    const sure = await confirm({
      title: 'Delete this photo?',
      text: 'It is gone for good. This cannot be undone.',
      confirm: 'Delete photo',
      danger: true,
    });
    if (!sure) return;
    onDelete(index);
    await change(photosDelete({ path: { id } }));
    toasts.done('The photo is deleted.');
  });

  return (
    <Stack>
      <div className={classes.large}>
        <Picture key={id} id={id} alt={`Photo ${index + 1} of ${displayName}`} />
      </div>
      {photos.length > 1 && (
        <div className={classes.steps}>
          <ActionIcon
            aria-label="Previous photo"
            onClick={() => onChange(photos.at(index - 1)!.id)}
          >
            <IconChevronLeft aria-hidden />
          </ActionIcon>
          <ActionIcon
            aria-label="Next photo"
            onClick={() => onChange(photos[(index + 1) % photos.length]!.id)}
          >
            <IconChevronRight aria-hidden />
          </ActionIcon>
        </div>
      )}
      <Group justify="center" gap="xs">
        {isOwn && !isMain && (
          <Button variant="default" onClick={() => void setMain.run()} aria-disabled={setMain.busy}>
            Use as main photo
          </Button>
        )}
        {!isOwn && <ReportButton kind="Photo" targetId={id} name="this photo" />}
        {(isOwn || hasPermission(user, 'Moderator')) && (
          <Button variant="subtle" color="red" onClick={() => void remove.run()}>
            Delete
          </Button>
        )}
      </Group>
    </Stack>
  );
}
