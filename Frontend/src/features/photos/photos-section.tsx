import { Stack, UnstyledButton } from '@mantine/core';
import { IconPhoto } from '@tabler/icons-react';
import { useEffect, useRef, useState } from 'react';
import { useOutletContext } from 'react-router';
import type { MemberDto } from '../../api/generated';
import { Badge } from '../../shared/badge';
import { useUser } from '../../shared/session/user-context';
import { StatePanel } from '../../shared/states/state-panel';
import { AddPhoto } from './add-photo';
import { PhotoDialog } from './photo-dialog';
import classes from './photos.module.css';
import { Picture } from './picture';

/** The photos of the member whose page this is in. */
export function Component() {
  const member = useOutletContext<MemberDto>();
  const isOwn = useUser().id === member.id;
  const [opened, setOpened] = useState<string | null>(null);
  const { photos, displayName } = member;
  const section = useRef<HTMLDivElement>(null);
  /** The place of the photo that is being deleted, and how many there were. */
  const deleted = useRef<{ index: number; count: number }>(null);

  useEffect(() => {
    const gone = deleted.current;
    deleted.current = null;
    // The server can also have refused it, and this is a later change.
    if (!gone || photos.length >= gone.count) return;
    const thumbs = section.current?.querySelectorAll<HTMLElement>('li button');
    (thumbs?.[Math.min(gone.index, thumbs.length - 1)] ?? section.current)?.focus();
  }, [photos]);

  return (
    <Stack gap="lg" ref={section} tabIndex={-1}>
      {isOwn && <AddPhoto count={photos.length} />}
      {photos.length === 0 && (
        <StatePanel icon={IconPhoto} title="No photos yet">
          {isOwn
            ? 'The first one is also the picture next to your name.'
            : `${displayName} has not added any.`}
        </StatePanel>
      )}
      <ul className={classes.grid}>
        {photos.map(({ id, isMain }, index) => (
          <li key={id}>
            <UnstyledButton className={classes.thumb} onClick={() => setOpened(id)}>
              <Picture id={id} alt={`Photo ${index + 1} of ${displayName}`} />
              {isMain && isOwn && (
                <span className={classes.mark}>
                  <Badge>Main photo</Badge>
                </span>
              )}
            </UnstyledButton>
          </li>
        ))}
      </ul>
      <PhotoDialog
        member={member}
        opened={opened}
        onChange={setOpened}
        onDelete={(index) => (deleted.current = { index, count: photos.length })}
      />
    </Stack>
  );
}
