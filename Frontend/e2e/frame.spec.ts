import { expect, test } from '@playwright/test';
import { createHandlers } from '../src/mocks/handlers';
import {
  checkPages,
  expectAccessible,
  expectLargeTargets,
  expectNoSidewaysScroll,
  expectRoomForWiderText,
  inBothThemes,
  open,
  ready,
  shoot,
} from './support';

const member = { user: 'bob' };
const moderator = { user: 'sam' };
const administrator = { user: 'ava' };
const auditReader = { user: 'ida' };

checkPages([
  { name: 'not-found', path: '/no-such-page', heading: 'Page not found', scenario: member },
  { name: 'forbidden', path: '/admin/users', heading: 'You may not open this', scenario: member },
  {
    name: 'long-name',
    path: '/activities',
    heading: 'Activities',
    scenario: {
      ...moderator,
      app: {
        name: 'Meetings of the Northern Regional Office',
        links: {
          privacy: 'https://example.com/privacy',
          terms: 'https://example.com/terms',
          contact: 'mailto:team@example.com',
        },
      },
    },
  },
]);

inBothThemes(() => {
  test('the menu of the own picture', async ({ page, isMobile }) => {
    await open(page, '/activities', administrator);
    await page.getByRole('button', { name: 'Menu of Ava Moreno, 3 open reports' }).click();
    await expect(page.getByRole('menuitem', { name: 'Administration' })).toBeVisible();
    const isPhone = isMobile && page.viewportSize()!.width < 768;
    await expect(page.getByRole('menuitem', { name: 'Activities' })).toBeVisible({
      visible: isPhone,
    });
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    // Menus open at the end of the document, outside of every landmark. That is a rule of good practice, not of WCAG.
    await expectAccessible(page, ['region']);
    await shoot(page, 'menu');
    await expectRoomForWiderText(page);
  });

  test('the line for a lost connection', async ({ page, context }) => {
    await open(page, '/activities', member);
    await ready(page, 'Activities');
    await context.setOffline(true);
    await expect(page.getByText('You are offline.')).toBeVisible();
    await expectAccessible(page);
    await shoot(page, 'offline');
  });
});

test('goes through the administration at every size', async ({ page, isMobile }) => {
  await open(page, '/admin/users', administrator);
  await ready(page, 'Users');
  const isPhone = isMobile && page.viewportSize()!.width < 768;
  for (const name of ['Audit', 'API errors', 'Log files', 'Status', 'Settings', 'Users']) {
    if (isPhone) {
      await page.getByRole('button', { name: /^Administration:/ }).click();
      await page.getByRole('menuitem', { name }).click();
    } else {
      await page
        .getByRole('navigation', { name: 'Administration' })
        .getByRole('link', { name })
        .click();
    }
    await ready(page, name);
    await expect(page).toHaveTitle(`${name} · LetsMeet`);
    await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  }
});

test('somebody who only reads the audit finds only the audit', async ({ page }) => {
  await open(page, '/activities', auditReader);
  await page.getByRole('button', { name: 'Menu of Ida Novak' }).click();
  await expect(page.getByRole('menuitem', { name: 'Moderation' })).toHaveCount(0);
  await page.getByRole('menuitem', { name: 'Administration' }).click();
  await ready(page, 'Audit');
  await expect(page.getByRole('navigation', { name: 'Administration' })).toHaveCount(0);
});

test('everything can be reached with the keyboard', async ({ page }) => {
  await open(page, '/activities', administrator);
  await ready(page, 'Activities');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('main')).toBeFocused();
  await page.getByRole('button', { name: /^Menu of Ava/ }).focus();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('menu')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('button', { name: /^Menu of Ava/ })).toBeFocused();
});

test('signing out in one tab counts in the other one', async ({ page, context }) => {
  const oneServer = createHandlers(member);
  const other = await context.newPage();
  await open(page, '/account', member, oneServer);
  await ready(page, 'Account');
  await open(other, '/activities', member, oneServer);
  await ready(other, 'Activities');

  await page.getByRole('button', { name: /^Menu of/ }).click();
  await page.getByRole('menuitem', { name: 'Sign out' }).click();
  await ready(page, 'Sign in');
  expect(new URL(page.url()).search).toBe('');
  await ready(other, 'Sign in');
});

test('the colors can be chosen and stay', async ({ page }) => {
  await open(page, '/activities', member);
  await page.getByRole('button', { name: /^Menu of/ }).click();
  await page.getByRole('menuitemradio', { name: 'Dark' }).click();
  const html = page.locator('html');
  await expect(html).toHaveAttribute('data-mantine-color-scheme', 'dark');
  await page.reload();
  await expect(html).toHaveAttribute('data-mantine-color-scheme', 'dark');
});
