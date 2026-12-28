import { AppError } from '../../api/app-error';
import { smallestSquare } from './crop';

export const pictureTypes = ['image/jpeg', 'image/png', 'image/webp'];

/**
 * The server keeps 640 pixels and refuses a picture with too many of them, which the camera of a phone easily has. This is enough to come
 * closer when choosing the part.
 */
const longestSide = 2560;
/** A larger file is not opened at all, because a phone could run out of memory. */
const largestFile = 50 * 1024 * 1024;

interface Size {
  width: number;
  height: number;
}

/**
 * The picture as it goes to the server: the file itself, or a smaller JPEG when it has too many pixels or bytes. The smaller one is drawn
 * upright and says nothing about its orientation, so nobody can turn it again. Throws an `AppError` with a text for the person.
 */
export async function prepare(file: File, mostBytes: number): Promise<File> {
  if (!pictureTypes.includes(file.type)) throw mistake('Choose a JPEG, PNG or WebP picture.');
  if (file.size > largestFile) {
    throw mistake(`This file is too large. It can have up to ${megabytes(largestFile)}.`);
  }
  const address = URL.createObjectURL(file);
  try {
    const picture = await open(address);
    const natural = { width: picture.naturalWidth, height: picture.naturalHeight };
    const size = sizeToSend(natural);
    if (Math.min(size.width, size.height) < smallestSquare) {
      throw mistake(
        `This picture is too small or too narrow. Each side needs at least ${smallestSquare} pixels.`,
      );
    }
    const isSmall = size.width === natural.width && file.size <= mostBytes;
    const sent = isSmall ? file : await draw(picture, size);
    if (sent.size > mostBytes) {
      throw mistake(`This picture is too large. It can have up to ${megabytes(mostBytes)}.`);
    }
    return sent;
  } finally {
    URL.revokeObjectURL(address);
  }
}

/** The same shape with at most 2560 pixels on the longer side. */
export function sizeToSend({ width, height }: Size): Size {
  const factor = Math.min(1, longestSide / Math.max(width, height));
  return { width: Math.round(width * factor), height: Math.round(height * factor) };
}

/** The browser turns the picture upright, as its file says. Its natural size is the one after that. */
async function open(address: string): Promise<HTMLImageElement> {
  const picture = new Image();
  picture.src = address;
  try {
    await picture.decode();
    return picture;
  } catch (cause) {
    throw mistake('This file cannot be opened as a picture. Choose another one.', cause);
  }
}

async function draw(picture: HTMLImageElement, { width, height }: Size): Promise<File> {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  try {
    const context = canvas.getContext('2d')!;
    // A JPEG has no transparent places. They would become black.
    context.fillStyle = '#fff';
    context.fillRect(0, 0, width, height);
    context.imageSmoothingQuality = 'high';
    context.drawImage(picture, 0, 0, width, height);
    const type = 'image/jpeg';
    const drawn = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, type, 0.9));
    if (!drawn) throw new Error('The canvas gave no picture.');
    return new File([drawn], 'photo.jpg', { type });
  } catch (cause) {
    throw mistake(
      `Your browser cannot make this picture smaller. Choose one with at most ${longestSide} pixels on its longer side, or use another browser.`,
      cause,
    );
  }
}

function megabytes(bytes: number): string {
  return `${Math.floor((bytes / 1024 / 1024) * 10) / 10} MB`;
}

function mistake(message: string, cause?: unknown): AppError {
  return new AppError('invalid', { message, cause });
}
