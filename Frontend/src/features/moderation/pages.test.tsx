import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { openApp } from '../../mocks/render';

it.each([
  ['/moderation', 'Moderation'],
  ['/moderation/1', 'Report'],
])('%s has its page', async (path, heading) => {
  openApp(path, { user: 'sam' });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(heading);
  expect(document.title).toBe(`${heading} · LetsMeet`);
});
