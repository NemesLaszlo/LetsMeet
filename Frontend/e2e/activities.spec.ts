import { expect, test } from '@playwright/test';
import { activityId } from '../src/mocks/demo/activities';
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

/** By the numbers in `src/mocks/demo/activities.ts`. */
const museum = `/activities/${activityId(3)}`;
const newYork = `/activities/${activityId(5)}`;
const river = `/activities/${activityId(7)}`;
const cider = `/activities/${activityId(8)}`;
const crowded = `/activities/${activityId(9)}`;
const longTitle =
  'A walk along the river with a long stop at the old boat house and coffee for everybody';
/** What Mantine opens at the end of the document is outside of every landmark. That is a rule of good practice, not of WCAG. */
const outside = ['region'];

checkPages([
  { name: 'activities', path: '/activities', heading: 'Activities', scenario: { user: 'bob' } },
  {
    name: 'activities-empty',
    path: '/activities?show=Going&from=2035-01-01',
    heading: 'Activities',
    scenario: { user: 'zoe' },
  },
  {
    name: 'activities-failed',
    path: '/activities',
    heading: 'Activities',
    scenario: { user: 'bob', broken: [{ path: '/api/activities', how: 500 }] },
  },
  { name: 'activity', path: museum, heading: 'Museum night', scenario: { user: 'ida' } },
  { name: 'activity-host', path: museum, heading: 'Museum night', scenario: { user: 'bob' } },
  {
    name: 'activity-far-away',
    path: newYork,
    heading: 'Breakfast before the bridge',
    scenario: { user: 'sam' },
  },
  { name: 'activity-long', path: river, heading: longTitle, scenario: { user: 'jane' } },
  {
    name: 'activity-canceled',
    path: cider,
    heading: 'Tasting: six ciders',
    scenario: { user: 'jane' },
  },
  {
    name: 'activity-crowded',
    path: crowded,
    heading: 'Everybody meets',
    scenario: { user: 'zoe' },
  },
  {
    name: 'activity-gone',
    path: `/activities/${activityId(999)}`,
    heading: 'Activity',
    scenario: { user: 'bob' },
  },
  {
    name: 'new-activity',
    path: '/activities/new',
    heading: 'New activity',
    scenario: { user: 'bob' },
  },
  {
    name: 'edit-activity',
    path: `${museum}/edit`,
    heading: 'Edit activity',
    scenario: { user: 'bob' },
  },
]);

inBothThemes(() => {
  test('the list from a day on', async ({ page, viewport }) => {
    await open(page, '/activities', { user: 'bob' });
    await ready(page, 'Activities');
    // Next to the list there is room for the calendar only on a wide screen.
    const isWide = viewport!.width >= 992;
    if (!isWide) await page.getByRole('button', { name: 'Pick a day' }).click();
    await page.getByRole('button', { name: 'Next month' }).click();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'activities-calendar');
    await expectRoomForWiderText(page);
    await page.getByRole('button', { name: /^10 / }).click();
    await expect(page).toHaveURL(/from=\d{4}-\d{2}-10$/);
    await expect(page.getByRole('article').first()).toBeVisible();
    if (!isWide) await page.getByRole('button', { name: /^From / }).click();
    await page.getByRole('button', { name: 'Show from now on' }).click();
    await expect(page).toHaveURL(/\/activities$/);
  });
});

test('the list goes on when its end comes near', async ({ page }) => {
  await open(page, '/activities', { user: 'bob' });
  await ready(page, 'Activities');
  await expect(page.getByRole('article')).toHaveCount(20);
  await page.getByRole('article').last().scrollIntoViewIfNeeded();
  await expect(page.getByRole('article')).toHaveCount(24);
});

test('nothing lies over the people who go while the page scrolls', async ({ page }) => {
  await open(page, museum, { user: 'bob' });
  await ready(page, 'Museum night');
  await expect(page.getByRole('list', { name: 'Comments' })).toBeVisible();
  await page.evaluate(() => scrollTo(0, 400));
  const bottomOf = (name: string) =>
    page.getByRole('region', { name }).evaluate((one) => one.getBoundingClientRect().bottom);
  const top = await page
    .getByRole('heading', { name: /going$/ })
    .evaluate((one) => one.getBoundingClientRect().top);
  expect(await bottomOf('When and where')).toBeLessThan(top);
});

test('from the form to the page, joined and left by others', async ({ page }) => {
  await open(page, '/activities/new', { user: 'bob' });
  await ready(page, 'New activity');
  await page.getByLabel('Title').fill('Chess in the park');
  await page.getByRole('combobox', { name: 'Category' }).click();
  await page.getByRole('option', { name: 'Culture' }).click();
  await page.getByLabel('Description').fill('Bring a board if you have one.');
  await page.getByLabel('City').fill('Budapest');
  await page.getByLabel('Meeting point').fill('Fountain');
  await page.getByRole('button', { name: 'Start' }).click();
  await page.getByRole('button', { name: 'Next month' }).click();
  await page.getByRole('button', { name: /^10 / }).click();
  await page.getByRole('button', { name: 'Use this time' }).click();
  await expect(page.getByRole('button', { name: /^Start/ })).toContainText('6:00 PM');
  await page.getByRole('button', { name: 'Create activity' }).click();

  await ready(page, 'Chess in the park');
  await expect(page.getByRole('region', { name: 'When and where' })).toContainText('6:00');
  await expect(page.getByRole('heading', { name: '1 going' })).toBeVisible();
  await page.getByRole('button', { name: 'Delete' }).click();
  const question = page.getByRole('dialog', { name: 'Delete “Chess in the park”?' });
  await question.getByRole('button', { name: 'Delete activity' }).click();
  await ready(page, 'Activities');
});
