import { Stack, UnstyledButton } from '@mantine/core';
import { IconPhoto } from '@tabler/icons-react';
import { useRef, useState } from 'react';
import { useOutletContext } from 'react-router';
import type { MemberDto } from '../../api/generated';
import { Badge } from '../../shared/badge';
import { Photo } from '../../shared/member/photo';
import { useUser } from '../../shared/session/user-context';
import { StatePanel } from '../../shared/states/state-panel';
import { useFocusAfterRemoval } from '../../shared/use-focus-after-removal';
import { AddPhoto } from './add-photo';
import { PhotoDialog } from './photo-dialog';
import classes from './photos.module.css';

/** The photos of the member whose page this is in. */
export function Component() {
  const member = useOutletContext<MemberDto>();
  const isOwn = useUser().id === member.id;
  const [opened, setOpened] = useState<string | null>(null);
  const { photos, displayName } = member;
  const section = useRef<HTMLDivElement>(null);
  const removing = useFocusAfterRemoval(
    section,
    photos.map(({ id }) => id),
  );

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
              <Photo id={id} alt={`Photo ${index + 1} of ${displayName}`} />
              {isMain && isOwn && (
                <span className={classes.mark}>
                  <Badge>Main photo</Badge>
                </span>
              )}
            </UnstyledButton>
          </li>
        ))}
      </ul>
      <PhotoDialog member={member} opened={opened} onChange={setOpened} onDelete={removing} />
    </Stack>
  );
}
