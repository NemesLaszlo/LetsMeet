/** The server keeps a square of at least this many pixels. */
export const smallestSquare = 200;

interface Size {
  width: number;
  height: number;
}

/** A closer look than this would leave less than the smallest square. More than five times is hard to control with a finger. */
export function largestZoom({ width, height }: Size): number {
  return Math.min(5, Math.max(1, Math.min(width, height) / smallestSquare));
}

/**
 * The square in whole pixels of the picture, as the server takes it. The crop component calculates with fractions, which can end a pixel
 * outside of the picture or below the smallest size.
 */
export function squareOf(area: { x: number; y: number; width: number }, picture: Size) {
  const cropSize = between(
    smallestSquare,
    Math.round(area.width),
    Math.min(picture.width, picture.height),
  );
  return {
    cropX: between(0, Math.round(area.x), picture.width - cropSize),
    cropY: between(0, Math.round(area.y), picture.height - cropSize),
    cropSize,
  };
}

function between(least: number, value: number, most: number): number {
  return Math.min(most, Math.max(least, value));
}
