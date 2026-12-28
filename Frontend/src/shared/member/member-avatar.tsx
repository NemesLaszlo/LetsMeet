import { useState } from 'react';
import { photoAddress } from './photo-address';
import classes from './member-avatar.module.css';

interface Props {
  name: string;
  photoId: string | null | undefined;
  /** In pixels. */
  size?: number;
}

/**
 * The main photo of a member, or the first letters of the name. It is decoration next to the name, so a screen reader skips it. Where it
 * stands alone, the link or button around it needs the name as its label.
 */
export function MemberAvatar({ name, photoId, size = 40 }: Props) {
  // A photo can be deleted while a list still names it.
  const [missing, setMissing] = useState<string>();
  const hasPhoto = photoId && photoId !== missing;
  return (
    <span
      className={classes.avatar}
      style={{ width: size, height: size, fontSize: size * 0.4 }}
      aria-hidden
    >
      {hasPhoto ? (
        <img src={photoAddress(photoId, 'thumb')} alt="" onError={() => setMissing(photoId)} />
      ) : (
        initials(name)
      )}
    </span>
  );
}

/** One or two letters: "Ava Moreno" is AM, "ava" is A. */
function initials(name: string): string {
  const words = name.split(/\s+/).filter((word) => /^[\p{L}\p{N}]/u.test(word));
  const ends = words.length > 1 ? [words[0], words.at(-1)] : words;
  return ends.map((word) => [...(word ?? '')][0]?.toLocaleUpperCase('en-US')).join('') || '?';
}
