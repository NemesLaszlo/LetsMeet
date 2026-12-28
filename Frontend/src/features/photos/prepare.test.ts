import { beforeEach, describe, expect, it, vi } from 'vitest';
import { openPictures } from '../../mocks/pictures';
import { prepare, sizeToSend } from './prepare';

const megabyte = 1024 * 1024;

/** The browser tests make real pictures smaller: jsdom cannot draw. */
function file(type: string, size: number): File {
  return Object.defineProperty(new File(['x'], 'x', { type }), 'size', { value: size });
}

it.each([
  [
    { width: 8000, height: 6000 },
    { width: 2560, height: 1920 },
  ],
  [
    { width: 3000, height: 4000 },
    { width: 1920, height: 2560 },
  ],
  [
    { width: 2560, height: 900 },
    { width: 2560, height: 900 },
  ],
  [
    { width: 300, height: 200 },
    { width: 300, height: 200 },
  ],
])('%j is sent as %j', (picture, sent) => {
  expect(sizeToSend(picture)).toEqual(sent);
});

describe('prepare', () => {
  beforeEach(() => openPictures(1200, 800));

  it('leaves a picture as it is when it is small enough', async () => {
    const small = file('image/webp', 5 * megabyte);
    expect(await prepare(small, 5 * megabyte)).toBe(small);
    expect(URL.revokeObjectURL).toHaveBeenCalledOnce();
  });

  it.each([
    ['image/heic', 1, 'Choose a JPEG, PNG or WebP picture.'],
    ['image/jpeg', 51 * megabyte, 'This file is too large. It can have up to 50 MB.'],
  ])('does not open %s with %i bytes', async (type, size, message) => {
    await expect(prepare(file(type, size), 5 * megabyte)).rejects.toThrow(message);
    expect(URL.createObjectURL).not.toHaveBeenCalled();
  });

  it.each([
    [640, 150],
    [20_000, 1000],
  ])('refuses %i by %i pixels', async (width, height) => {
    openPictures(width, height);
    await expect(prepare(file('image/png', 1), megabyte)).rejects.toThrow(
      /too small or too narrow/,
    );
  });

  it('says when a file is no picture', async () => {
    vi.mocked(HTMLImageElement.prototype.decode).mockRejectedValue(new Error('EncodingError'));
    await expect(prepare(file('image/png', 1), megabyte)).rejects.toThrow(
      'This file cannot be opened as a picture.',
    );
  });

  it.each([
    ['many pixels', 8000, 1],
    ['many bytes', 1200, 6 * megabyte],
  ])('says when the browser cannot make one with %s smaller', async (_, width, size) => {
    openPictures(width, 800);
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
    await expect(prepare(file('image/jpeg', size), 5 * megabyte)).rejects.toThrow(
      /^Your browser cannot make this picture smaller/,
    );
  });
});
