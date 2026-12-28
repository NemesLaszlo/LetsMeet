import { Button, FileButton, Loader, Text } from '@mantine/core';
import { IconPhotoPlus } from '@tabler/icons-react';
import { type DragEvent, lazy, Suspense, useRef, useState } from 'react';
import { toAppError } from '../../api/app-error';
import { useAppInfo } from '../../shared/app-info';
import classes from './photos.module.css';
import { pictureTypes, prepare } from './prepare';

/** Loads only when somebody has picked a picture. */
const CropDialog = lazy(() => import('./crop-dialog'));

const loader = <Loader size="sm" role="status" aria-label="Opening the picture" />;

/** Picks a picture, or takes one that is dropped here, and opens the dialog that cuts it. */
export function AddPhoto({ count }: { count: number }) {
  const { maxPhotos, maxUploadBytes } = useAppInfo().photos;
  const [picked, setPicked] = useState<{ file: File; address: string } | null>(null);
  const [isPreparing, setIsPreparing] = useState(false);
  const [mistake, setMistake] = useState<string | null>(null);
  const [isOver, setIsOver] = useState(false);
  const reset = useRef<() => void>(null);

  async function pick(file: File | null | undefined): Promise<void> {
    // Or picking the same file again would do nothing.
    reset.current?.();
    if (!file || isPreparing) return;
    setMistake(null);
    setIsPreparing(true);
    try {
      const ready = await prepare(file, maxUploadBytes);
      setPicked({ file: ready, address: URL.createObjectURL(ready) });
    } catch (error) {
      setMistake(toAppError(error).message);
    } finally {
      setIsPreparing(false);
    }
  }

  function close(): void {
    if (picked) URL.revokeObjectURL(picked.address);
    setPicked(null);
  }

  function drop(event: DragEvent): void {
    event.preventDefault();
    setIsOver(false);
    void pick(event.dataTransfer.files[0]);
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
      <FileButton
        resetRef={reset}
        accept={pictureTypes.join(',')}
        onChange={(file) => void pick(file)}
      >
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
        JPEG, PNG or WebP. You choose the part to show.
      </Text>
      {mistake && (
        <Text c="var(--mantine-color-error)" role="alert" w="100%">
          {mistake}
        </Text>
      )}
      {isPreparing && loader}
      {picked && (
        <Suspense fallback={loader}>
          <CropDialog {...picked} onClose={close} />
        </Suspense>
      )}
    </div>
  );
}
