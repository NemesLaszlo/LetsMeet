import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { openApp } from '../../mocks/render';

it.each([
  ['/admin/audit', 'Audit', 'AuditReader'],
  ['/admin/errors', 'API errors', 'ErrorAuditReader'],
  ['/admin/logs', 'Log files', 'LogFilesReader'],
  ['/admin/status', 'Status', 'StatusReader'],
  ['/admin/settings', 'Settings', 'SuperAdmin'],
] as const)('%s has its page', async (path, heading, holds) => {
  openApp(path, { user: 'bob', holds });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(heading);
  expect(document.title).toBe(`${heading} · LetsMeet`);
});
