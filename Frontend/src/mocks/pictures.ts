import { vi } from 'vitest';

/** jsdom opens no pictures. From now on every file is one of this size, and has the address `blob:picture`. */
export function openPictures(width: number, height: number): void {
  URL.createObjectURL = vi.fn(() => 'blob:picture');
  URL.revokeObjectURL = vi.fn();
  Object.defineProperties(HTMLImageElement.prototype, {
    decode: { value: vi.fn(() => Promise.resolve()), configurable: true },
    naturalWidth: { value: width, configurable: true },
    naturalHeight: { value: height, configurable: true },
    offsetWidth: { value: 300, configurable: true },
    offsetHeight: { value: (300 * height) / width, configurable: true },
  });
}
