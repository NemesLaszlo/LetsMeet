import { DEFAULT_THEME, mergeMantineTheme } from '@mantine/core';
import { describe, expect, it } from 'vitest';
import { navy, red, teal } from './colors';
import { colorVariables, theme } from './theme';

function luminance(color: string): number {
  const [r = 0, g = 0, b = 0] = [1, 3, 5]
    .map((start) => parseInt(color.slice(start, start + 2), 16) / 255)
    .map((part) => (part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(one: string, other: string): number {
  const [dark = 0, light = 0] = [luminance(one), luminance(other)].sort((a, b) => a - b);
  return (light + 0.05) / (dark + 0.05);
}

const { light, dark } = colorVariables(mergeMantineTheme(DEFAULT_THEME, theme));

describe('the colors have enough contrast for text (WCAG AA, 4.5 to 1)', () => {
  const textColors = ['text', 'dimmed', 'placeholder', 'anchor', 'error'];
  const schemes = { light: { ...light, fields: '#ffffff' }, dark: { ...dark, fields: '#2c2e32' } };

  for (const [scheme, values] of Object.entries(schemes)) {
    const colors = values as Record<string, string>;
    const surfaces = [colors['--app-page'], colors['--mantine-color-body'], colors.fields];
    it.each(textColors)(`${scheme}: %s on every surface`, (name) => {
      for (const surface of surfaces) {
        expect(contrast(colors[`--mantine-color-${name}`] ?? '', surface ?? '')).toBeGreaterThan(
          4.5,
        );
      }
    });
  }

  it.each([
    ['navy in the light', navy[8]],
    ['navy in the dark', navy[5]],
    ['red in the light', red[8]],
    ['red in the dark', red[5]],
  ])('white on %s', (_, color) => {
    expect(contrast('#ffffff', color)).toBeGreaterThan(4.5);
  });

  it.each(['navy', 'red'])('a quiet %s button in the dark', (name) => {
    const colors = dark as Record<string, string>;
    const text = colors[`--mantine-color-${name}-light-color`] ?? '';
    const grounds = ['light', 'light-hover'].map((state) => `--mantine-color-${name}-${state}`);
    for (const ground of [...grounds, '--mantine-color-body']) {
      expect(contrast(text, colors[ground] ?? '')).toBeGreaterThan(4.5);
    }
  });

  it('teal text on white uses shade 7, and shade 5 is not for text', () => {
    expect(contrast(teal[7], '#ffffff')).toBeGreaterThan(4.5);
    expect(contrast(teal[5], '#ffffff')).toBeLessThan(3);
  });
});

it('keeps the two colors of LetsMeet', () => {
  expect(navy[8]).toBe('#182a73');
  expect(teal[5]).toBe('#20a7ac');
});
