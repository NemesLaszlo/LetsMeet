import type { MantineColorsTuple } from '@mantine/core';

/** The main color: buttons, links and the current place. Shade 8 is the navy of LetsMeet. */
export const navy: MantineColorsTuple = [
  '#eef1fa',
  '#dce2f4',
  '#b9c4e8',
  '#99a8de',
  '#7588cf',
  '#4c62bd',
  '#394ea6',
  '#283b8c',
  '#182a73',
  '#101d54',
];

/**
 * The second color, for small marks. Shade 5 is the teal of LetsMeet. White text on it has a contrast of 2.9 to 1, too little for WCAG
 * AA, so it never lies under text. Teal text uses shade 7, in the dark shade 4.
 */
export const teal: MantineColorsTuple = [
  '#e7f6f6',
  '#cdeced',
  '#9fd9db',
  '#6cc5c8',
  '#42b5b9',
  '#20a7ac',
  '#198d91',
  '#147377',
  '#0f595c',
  '#0a4143',
];

/** Deleting, and what is wrong. */
export const red: MantineColorsTuple = [
  '#fcedef',
  '#f8d9dc',
  '#f0b3b9',
  '#ec9aa2',
  '#e07680',
  '#c93d4a',
  '#c02f3d',
  '#b32634',
  '#a31f2d',
  '#7c1621',
];
