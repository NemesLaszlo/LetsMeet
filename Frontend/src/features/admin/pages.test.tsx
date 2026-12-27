import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { openApp } from '../../mocks/render';

it.each([
  ['/admin/audit', 'Audit'],
  ['/admin/errors', 'API errors'],
  ['/admin/logs', 'Log files'],
  ['/admin/status', 'Status'],
  ['/admin/settings', 'Settings'],
])('%s has its page', async (path, heading) => {
  openApp(path, { user: 'ava' });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(heading);
  expect(document.title).toBe(`${heading} · LetsMeet`);
});
