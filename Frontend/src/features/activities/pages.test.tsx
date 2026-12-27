import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { openApp } from '../../mocks/render';

it.each([
  ['/activities', 'Activities'],
  ['/activities/new', 'New activity'],
  ['/activities/1', 'Activity'],
  ['/activities/1/edit', 'Edit activity'],
])('%s has its page', async (path, heading) => {
  openApp(path, { user: 'bob' });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(heading);
  expect(document.title).toBe(`${heading} · LetsMeet`);
});
