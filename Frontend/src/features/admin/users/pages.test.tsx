import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { openApp } from '../../../mocks/render';

it.each([['/admin/users', 'Users']])('%s has its page', async (path, heading) => {
  openApp(path, { user: 'bob', holds: 'UserReader' });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(heading);
  expect(document.title).toBe(`${heading} · LetsMeet`);
});
