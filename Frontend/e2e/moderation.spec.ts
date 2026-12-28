import { expect, test } from '@playwright/test';
import { reportId } from '../src/mocks/demo/reports';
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

const report = (number: number) => `/moderation/${reportId(number)}`;
const scenario = { user: 'sam' };

checkPages([
  { name: 'moderation', path: '/moderation', heading: 'Moderation', scenario },
  { name: 'moderation-closed', path: '/moderation?show=closed', heading: 'Moderation', scenario },
  { name: 'report-comment', path: report(1), heading: 'Report', scenario },
  { name: 'report-photo', path: report(3), heading: 'Report', scenario },
  { name: 'report-member', path: report(4), heading: 'Report', scenario: { user: 'ava' } },
  { name: 'report-about-reader', path: report(5), heading: 'Report', scenario },
  { name: 'report-closed', path: report(7), heading: 'Report', scenario },
]);

inBothThemes(() => {
  test('the question before something is removed', async ({ page }) => {
    await open(page, report(1), scenario);
    await ready(page, 'Report');
    await page.getByRole('button', { name: 'Remove comment' }).click();
    const question = page.getByRole('dialog', { name: 'Remove this comment?' });
    await expect(question).toBeVisible();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    // Mantine opens it at the end of the document, outside of every landmark.
    await expectAccessible(page, ['region', 'landmark-no-duplicate-banner', 'landmark-unique']);
    await shoot(page, 'report-remove');
    await expectRoomForWiderText(page);
    await question.getByRole('button', { name: 'Remove comment' }).click();
    await ready(page, 'Moderation');
    await expect(page.getByText('The report is closed.')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Comment by Mia Castellanos' })).toBeHidden();
  });

  test('closing the report after a text was cleared', async ({ page }) => {
    await open(page, report(4), scenario);
    await ready(page, 'Report');
    await page.getByRole('button', { name: 'Clear text' }).click();
    const question = page.getByRole('dialog', { name: 'Clear this text?' });
    await question.getByRole('button', { name: 'Clear text' }).click();
    await expect(question).toBeHidden();
    const next = page.getByRole('button', { name: 'Close as handled' });
    await expect(next).toBeFocused();
    await expectLargeTargets(page);
    await expectAccessible(page);
    await shoot(page, 'report-cleared');
    await next.press('Enter');
    await ready(page, 'Moderation');
    await expect(page.getByRole('link', { name: 'Member Jane Whitfield' })).toBeHidden();
  });
});
