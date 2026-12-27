import { expect, test } from '@playwright/test';
import type { Scenario } from '../src/mocks/scenario';
import {
  checkPages,
  expectAccessible,
  expectLargeTargets,
  inBothThemes,
  open,
  ready,
  shoot,
} from './support';

const everyMethod: Scenario = {
  methods: { directory: true, windows: true, providers: ['microsoft', 'google', 'okta'] },
};

const everyLink = {
  privacy: 'https://example.com/privacy',
  terms: 'https://example.com/terms',
  contact: 'mailto:team@example.com',
};

checkPages([
  { name: 'sign-in', path: '/sign-in', heading: 'Sign in' },
  { name: 'sign-in-every-method', path: '/sign-in', heading: 'Sign in', scenario: everyMethod },
  {
    name: 'sign-in-demo',
    path: '/sign-in',
    heading: 'Sign in',
    scenario: { app: { demo: true }, methods: { passwordResetByMail: false } },
  },
  {
    name: 'sign-in-footer',
    path: '/sign-in',
    heading: 'Sign in',
    scenario: { app: { links: everyLink } },
  },
  {
    name: 'sign-in-providers-only',
    path: '/sign-in',
    heading: 'Sign in',
    scenario: {
      methods: {
        local: false,
        registrationOpen: false,
        passwordResetByMail: false,
        providers: ['okta'],
      },
    },
  },
  {
    name: 'setup',
    path: '/',
    heading: 'Set up LetsMeet',
    scenario: { methods: { setupOpen: true, registrationOpen: false } },
  },
  {
    name: 'sign-in-failed',
    path: '/sign-in',
    heading: 'Sign in',
    scenario: { broken: [{ path: '/api/account/methods', how: 500 }] },
  },
  {
    name: 'sign-in-offline',
    path: '/sign-in',
    heading: 'Sign in',
    scenario: { broken: [{ path: '/api/account/methods', how: 'offline' }] },
  },
  { name: 'register', path: '/register', heading: 'Create an account' },
  { name: 'forgot-password', path: '/forgot-password', heading: 'Forgot your password?' },
]);

inBothThemes(() => {
  test('mistakes in the form for the first administrator', async ({ page }) => {
    await open(page, '/', { methods: { setupOpen: true } });
    await ready(page, 'Set up LetsMeet');
    await page.getByRole('button', { name: 'Create administrator' }).click();
    await expect(page.getByText('Enter a user name.')).toBeVisible();
    await expect(page.getByLabel('User name')).toBeFocused();
    await expectLargeTargets(page);
    await shoot(page, 'setup-mistakes', { whole: true });
  });

  test('a refused password', async ({ page }) => {
    await open(page, '/sign-in');
    await page.getByLabel('User name').fill('bob');
    await page.getByLabel('Password', { exact: true }).fill('wrong');
    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page.getByRole('alert')).toContainText('is not right');
    await expect(page.getByLabel('Password', { exact: true })).toBeFocused();
    await expectAccessible(page);
    await shoot(page, 'sign-in-refused');
  });
});

test('signs in and comes back to the page that was asked for', async ({ page }) => {
  await open(page, '/account');
  await ready(page, 'Sign in');
  await page.getByLabel('User name').fill('bob');
  await page.getByLabel('Password', { exact: true }).fill('a password');
  await page.keyboard.press('Enter');
  await ready(page, 'Account');
  expect(new URL(page.url()).pathname).toBe('/account');
  await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
});

test('a provider gets the page to come back to, and never another site', async ({ page }) => {
  await open(page, '/sign-in?returnUrl=/members/1', everyMethod);
  const link = page.getByRole('link', { name: 'Continue with Okta' });
  await expect(link).toHaveAttribute('href', '/api/account/login/okta?returnUrl=%2Fmembers%2F1');
  await page.goto('/sign-in?returnUrl=/.//evil.example');
  await expect(link).toHaveAttribute('href', '/api/account/login/okta?returnUrl=%2Factivities');
});

test('the keyboard of a phone does not cover the field in use', async ({ page }) => {
  const { width } = page.viewportSize()!;
  await open(page, '/', { methods: { setupOpen: true } });
  await ready(page, 'Set up LetsMeet');
  for (const label of ['User name', 'Email (optional)', 'Password', 'Repeat the password']) {
    await page.setViewportSize({ width, height: 740 });
    const field = page.getByLabel(label, { exact: true });
    await field.focus();
    await page.setViewportSize({ width, height: 320 });
    await expect(field).toBeInViewport({ ratio: 1 });
  }
});
