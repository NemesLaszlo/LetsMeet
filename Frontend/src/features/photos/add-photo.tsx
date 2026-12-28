import { Button, FileButton, Loader, Text } from '@mantine/core';
import { IconPhotoPlus } from '@tabler/icons-react';
import { type DragEvent, lazy, Suspense, useRef, useState } from 'react';
import { useAppInfo } from '../../shared/app-info';
import { mistakeInFile, pictureTypes } from './crop';
import classes from './photos.module.css';

/** Loads only when somebody has picked a picture. */
const CropDialog = lazy(() => import('./crop-dialog'));

/** Picks a picture, or takes one that is dropped here, and opens the dialog that cuts it. */
export function AddPhoto({ count }: { count: number }) {
  const { maxPhotos, maxUploadBytes } = useAppInfo().photos;
  const [picked, setPicked] = useState<{ file: File; address: string } | null>(null);
  const [mistake, setMistake] = useState<string | null>(null);
  const [isOver, setIsOver] = useState(false);
  const reset = useRef<() => void>(null);

  function pick(file: File | null | undefined): void {
    if (!file) return;
    const wrong = mistakeInFile(file, maxUploadBytes);
    setMistake(wrong);
    if (!wrong) setPicked({ file, address: URL.createObjectURL(file) });
    // Or picking the same file again would do nothing.
    reset.current?.();
  }

  function close(problem: string | null = null): void {
    if (picked) URL.revokeObjectURL(picked.address);
    setPicked(null);
    setMistake(problem);
  }

  function drop(event: DragEvent): void {
    event.preventDefault();
    setIsOver(false);
    pick(event.dataTransfer.files[0]);
  }

  if (count >= maxPhotos) {
    return (
      <Text c="dimmed">
        You have {count} photos, and that is the most. Delete one to add another.
      </Text>
    );
  }
  return (
    <div
      className={classes.add}
      data-over={isOver || undefined}
      onDragOver={(event) => {
        // Without this the browser opens the file instead of dropping it here.
        event.preventDefault();
        setIsOver(true);
      }}
      onDragLeave={() => setIsOver(false)}
      onDrop={drop}
    >
      <FileButton resetRef={reset} accept={pictureTypes.join(',')} onChange={pick}>
        {(props) => (
          <Button
            {...props}
            variant="default"
            leftSection={<IconPhotoPlus size={18} aria-hidden />}
          >
            Add a photo
          </Button>
        )}
      </FileButton>
      <Text c="dimmed" size="sm">
        JPEG, PNG or WebP
        {Number.isFinite(maxUploadBytes) &&
          `, up to ${Math.floor(maxUploadBytes / 1024 / 1024)} MB`}
        . You choose the part to show.
      </Text>
      {mistake && (
        <Text c="var(--mantine-color-error)" role="alert" w="100%">
          {mistake}
        </Text>
      )}
      {picked && (
        <Suspense fallback={<Loader size="sm" role="status" aria-label="Loading" />}>
          <CropDialog {...picked} onClose={close} />
        </Suspense>
      )}
    </div>
  );
}
