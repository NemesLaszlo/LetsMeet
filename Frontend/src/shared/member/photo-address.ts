/** Where the picture of a photo is. `thumb` is 128 pixels wide, `full` at most 640. */
export function photoAddress(photoId: string, size: 'thumb' | 'full'): string {
  return `/api/photos/${encodeURIComponent(photoId)}/${size}`;
}
