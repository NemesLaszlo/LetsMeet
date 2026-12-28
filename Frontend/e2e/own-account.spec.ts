import { readFile } from 'node:fs/promises';
import { expect, test } from '@playwright/test';
import { emptyZip } from '../src/features/account/own/mocks';
import { checkPages, open, ready } from './support';

checkPages([
  { name: 'own-account', path: '/account', heading: 'Account', scenario: { user: 'bob' } },
]);

// Only a browser tells whether the policy for content allows it, and what the file is called.
test('the own data arrives as a file, and the page stays', async ({ page }) => {
  await open(page, '/account', { user: 'bob' });
  await ready(page, 'Account');
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: 'Download my data' }).click(),
  ]);
  expect(download.suggestedFilename()).toBe('letsmeet-data.zip');
  expect(Uint8Array.from(await readFile(await download.path()))).toEqual(emptyZip);
  await expect(page.getByText('Your data is in your downloads.')).toBeVisible();
  await expect(page).toHaveURL(/\/account$/);
});
