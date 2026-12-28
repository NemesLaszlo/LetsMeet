import { IconPhotoOff } from '@tabler/icons-react';
import { useState } from 'react';
import { photoAddress } from '../../shared/member/photo-address';
import classes from './photos.module.css';

interface Props {
  id: string;
  alt: string;
}

/**
 * A photo, or a quiet sign in its place when it has been deleted in the meantime. Always the large file: the small one has 128 pixels, for the
 * picture next to a name.
 */
export function Picture({ id, alt }: Props) {
  const [missing, setMissing] = useState(false);
  if (missing) {
    return (
      <span className={classes.missing} role="img" aria-label={`${alt}, not available`}>
        <IconPhotoOff size={28} stroke={1.5} aria-hidden />
      </span>
    );
  }
  return (
    <img
      className={classes.picture}
      src={photoAddress(id, 'full')}
      alt={alt}
      loading="lazy"
      onError={() => setMissing(true)}
    />
  );
}
