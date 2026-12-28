import { ActionIcon, Button, Slider, Text } from '@mantine/core';
import { useForm } from '@mantine/form';
import { IconMinus, IconPlus } from '@tabler/icons-react';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import Cropper, { type Area, type MediaSize } from 'react-easy-crop';
import 'react-easy-crop/react-easy-crop.css';
import { photosUpload } from '../../api/generated';
import { Dialog } from '../../shared/dialog';
import { Form } from '../../shared/form/form';
import { toasts } from '../../shared/toasts';
import { largestZoom, smallestSquare, squareOf } from './crop';
import classes from './photos.module.css';
import { reloadPhotos } from './reload-photos';

interface Props {
  file: File;
  /** Where the browser has the file. */
  address: string;
  /** With a text when the picture cannot be used. */
  onClose: (problem?: string) => void;
}

/** Chooses the square of a picture with a finger, the mouse or the keyboard. The server cuts it, from the numbers of the square. */
export default function CropDialog({ file, address, onClose }: Props) {
  const client = useQueryClient();
  const form = useForm();
  const [crop, setCrop] = useState({ x: 0, y: 0 });
  const [zoom, setZoom] = useState(1);
  const [picture, setPicture] = useState({ width: 0, height: 0 });
  const [area, setArea] = useState<Area | null>(null);
  const mostZoom = largestZoom(picture);
  const step = (by: number) => setZoom((now) => Math.min(mostZoom, Math.max(1, now + by)));

  function opened({ naturalWidth: width, naturalHeight: height }: MediaSize): void {
    if (Math.min(width, height) < smallestSquare) {
      onClose(`This picture is too small. Each side needs at least ${smallestSquare} pixels.`);
    } else setPicture({ width, height });
  }

  return (
    <Dialog title="Choose the part to show" opened onClose={onClose}>
      <Form
        form={form}
        submitLabel="Add photo"
        actions={
          <Button variant="default" onClick={() => onClose()}>
            Cancel
          </Button>
        }
        send={async () => {
          // Without the numbers the server would take the middle, which is what the dialog shows at the beginning.
          await photosUpload({ body: { file, ...(area && squareOf(area, picture)) } });
          await reloadPhotos(client);
          toasts.done('Your photo is added.');
          onClose();
        }}
      >
        <div className={classes.cropper}>
          <Cropper
            image={address}
            aspect={1}
            crop={crop}
            zoom={zoom}
            maxZoom={mostZoom}
            showGrid={false}
            keyboardStep={8}
            disableAutomaticStylesInjection
            onCropChange={setCrop}
            onZoomChange={setZoom}
            onCropComplete={(_, pixels) => setArea(pixels)}
            onMediaLoaded={opened}
            mediaProps={{
              alt: '',
              onError: () =>
                onClose('This file cannot be opened as a picture. Choose another one.'),
            }}
            cropperProps={{ role: 'group', 'aria-label': 'Position. Move it with the arrow keys.' }}
          />
        </div>
        <Text size="sm" c="dimmed">
          Move the picture until the square shows what you want.
        </Text>
        <div className={classes.zoom}>
          <ActionIcon aria-label="Smaller" onClick={() => step(-0.25)}>
            <IconMinus aria-hidden />
          </ActionIcon>
          <Slider
            thumbLabel="Zoom"
            label={null}
            size="md"
            thumbSize={24}
            classNames={{ thumb: classes.zoomThumb }}
            min={1}
            max={Math.max(mostZoom, 1.01)}
            step={0.01}
            disabled={mostZoom === 1}
            value={zoom}
            onChange={setZoom}
          />
          <ActionIcon aria-label="Larger" onClick={() => step(0.25)}>
            <IconPlus aria-hidden />
          </ActionIcon>
        </div>
      </Form>
    </Dialog>
  );
}
