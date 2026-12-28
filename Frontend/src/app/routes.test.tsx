import { act, cleanup, screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { holding } from '../mocks/permissions';
import { openApp } from '../mocks/render';
import { type Permission, permissionTexts } from '../shared/permissions/texts';

it.each([
  ['ava', '/admin/nothing'],
  ['bob', '/nothing'],
])('for %s there is no page at %s', async (user, path) => {
  openApp(path, { user });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent('Page not found');
});

it.each([
  ['bob', '/', '/activities'],
  ['ava', '/admin', '/admin/users'],
  ['ida', '/admin', '/admin/audit'],
])('for %s %s leads to %s', async (user, from, to) => {
  const { address } = openApp(from, { user });
  await waitFor(() => expect(address()).toBe(to));
});

const pages: [Permission, path: string, heading: string][] = [
  ['Moderator', '/moderation', 'Moderation'],
  ['Moderator', '/moderation/1', 'Report'],
  ['UserReader', '/admin/users', 'Users'],
  ['AuditReader', '/admin/audit', 'Audit'],
  ['ErrorAuditReader', '/admin/errors', 'API errors'],
  ['LogFilesReader', '/admin/logs', 'Log files'],
  ['StatusReader', '/admin/status', 'Status'],
  ['SuperAdmin', '/admin/settings', 'Settings'],
];

describe('a permission opens its own pages and nothing else', () => {
  const all = Object.keys(permissionTexts) as Permission[];
  it.each(all)('%s', async (holds) => {
    const { router } = openApp('/activities', { user: 'bob', holds });
    await screen.findByRole('heading', { level: 1, name: 'Activities' });
    const opened = holding(holds);
    for (const [needed, path, heading] of pages) {
      await act(() => router.navigate(path));
      const expected = opened.includes(needed) ? heading : 'You may not open this';
      await waitFor(() =>
        expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(expected),
      );
    }
  });
});

it('the administration is closed for people without any of its pages', async () => {
  openApp('/admin', { user: 'sam' });
  expect(
    await screen.findByRole('heading', { level: 1, name: 'You may not open this' }),
  ).toBeInTheDocument();
});

it('the administration shows only the pages that the person can open', async () => {
  openApp('/admin/users', { user: 'ava' });
  const navigation = await screen.findByRole('navigation', { name: 'Administration' });
  expect(within(navigation).getAllByRole('link')).toHaveLength(6);
  cleanup();

  // With a single page there is nothing to choose.
  openApp('/admin/audit', { user: 'ida' });
  await screen.findByRole('heading', { level: 1, name: 'Audit' });
  expect(screen.queryByRole('navigation', { name: 'Administration' })).not.toBeInTheDocument();
});

it.each([
  ['bob', ['Activities'], ['My page', 'Account']],
  ['ida', ['Activities'], ['My page', 'Account', 'Administration']],
  ['sam', ['Activities', 'Moderation'], ['My page', 'Account', 'Moderation']],
  ['ava', ['Activities', 'Moderation'], ['My page', 'Account', 'Moderation', 'Administration']],
])('%s sees the places that are open to this person', async (userName, header, menu) => {
  const { user } = openApp('/activities', { user: userName });
  const navigation = await screen.findByRole('navigation', { name: 'Main' });
  const links = within(navigation).getAllByRole('link');
  expect(links.map((link) => link.firstChild?.textContent)).toEqual(header);

  await user.click(screen.getByRole('button', { name: /^Menu of/ }));
  const items = await screen.findAllByRole('menuitem');
  const labels = items.map((item) => item.textContent?.replace(/\d+$/, ''));
  // "Activities" is only in the menu of a phone, see e2e/frame.spec.ts.
  expect(labels).toEqual([...menu, 'Sign out']);
});

it('shows the name and the logo that an administrator has set', async () => {
  openApp('/activities', { user: 'bob', app: { name: 'Team Days', logo: '/api/app/logo' } });
  const link = await screen.findByRole('link', { name: 'Team Days, start page' });
  expect(within(link).getByRole('presentation')).toHaveAttribute('src', '/api/app/logo');
  expect(document.title).toBe('Activities · Team Days');
});

describe('the footer', () => {
  it.each(['/activities', '/sign-in'])('has only the links that are set at %s', async (path) => {
    openApp(path, {
      user: path === '/sign-in' ? undefined : 'bob',
      app: {
        links: { privacy: 'https://example.com/privacy', contact: 'mailto:team@example.com' },
      },
    });
    const footer = await screen.findByRole('contentinfo');
    const links = within(footer).getAllByRole('link');
    expect(links.map((link) => [link.textContent, link.getAttribute('href')])).toEqual([
      ['Privacy', 'https://example.com/privacy'],
      ['Contact', 'mailto:team@example.com'],
    ]);
  });

  it.each([{}, { terms: null, contact: '' }, { terms: 'javascript:alert(1)' }])(
    'is not there with %j',
    async (links) => {
      openApp('/activities', { user: 'bob', app: { name: 'Team Days', links } });
      await screen.findByRole('link', { name: 'Team Days, start page' });
      expect(screen.queryByRole('contentinfo')).not.toBeInTheDocument();
    },
  );
});
