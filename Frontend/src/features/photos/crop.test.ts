import { describe, expect, it } from 'vitest';
import { largestZoom, squareOf } from './crop';

const picture = { width: 1200, height: 800 };

describe('squareOf', () => {
  it.each([
    [
      { x: 200, y: 0, width: 800 },
      { cropX: 200, cropY: 0, cropSize: 800 },
    ],
    [
      { x: 10.4, y: 20.6, width: 300.5 },
      { cropX: 10, cropY: 21, cropSize: 301 },
    ],
    // A little outside, as fractions can end.
    [
      { x: -0.6, y: 0.4, width: 800.6 },
      { cropX: 0, cropY: 0, cropSize: 800 },
    ],
    [
      { x: 900.5, y: 500.5, width: 299.6 },
      { cropX: 900, cropY: 500, cropSize: 300 },
    ],
    // Never below what the server takes.
    [
      { x: 1000.2, y: 600.2, width: 199.4 },
      { cropX: 1000, cropY: 600, cropSize: 200 },
    ],
  ])('%j becomes %j', (area, square) => {
    expect(squareOf(area, picture)).toEqual(square);
  });
});

it('lets nobody come closer than the smallest square', () => {
  expect(largestZoom(picture)).toBe(4);
  expect(largestZoom({ width: 8000, height: 6000 })).toBe(5);
  expect(largestZoom({ width: 200, height: 900 })).toBe(1);
  expect(largestZoom({ width: 100, height: 100 })).toBe(1);
});
