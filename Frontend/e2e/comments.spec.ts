import { expect, type Page, test } from '@playwright/test';
import { remove, write } from '../src/features/comments/mocks';
import { activityId } from '../src/mocks/demo/activities';
import { createStandIn } from '../src/mocks/handlers';
import type { Scenario } from '../src/mocks/scenario';
import {
  collectErrors,
  expectAccessible,
  expectLargeTargets,
  expectNoSidewaysScroll,
  expectRoomForWiderText,
  inBothThemes,
  open,
  ready,
  shoot,
} from './support';

const museum = activityId(3);
const title = 'Museum night';
/** Menus open at the end of the document, outside of every landmark. That is a rule of good practice, not of WCAG. */
const outside = ['region'];
const noNegotiation: Scenario = {
  user: 'bob',
  app: { comments: { transports: ['WebSockets'] } },
};

const comments = (page: Page) => page.getByRole('list', { name: 'Comments' }).getByRole('article');
const field = (page: Page) => page.getByRole('textbox', { name: 'Write a comment' });

/** Opens the page of an activity and waits until it hears about new comments. */
async function openLive(page: Page, scenario: Scenario) {
  const standIn = createStandIn(scenario);
  await open(page, `/activities/${museum}`, scenario, standIn);
  await ready(page, title);
  await expect.poll(() => standIn.world.hub.hears(museum)).toBe(true);
  return standIn.world;
}

inBothThemes(() => {
  test('the comments with their field and a menu', async ({ page }) => {
    const errors = collectErrors(page);
    await openLive(page, { user: 'bob' });
    await expect(comments(page)).toHaveCount(6);
    await page.getByRole('heading', { name: 'Comments' }).evaluate((one) => one.scrollIntoView());
    await page.evaluate(() => scrollBy(0, -80));
    await shoot(page, 'comments');
    await page.getByRole('button', { name: 'More about the comment of Zoe' }).click();
    await expect(page.getByRole('menuitem', { name: 'Remove' })).toBeVisible();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'comments-menu');
    await expectRoomForWiderText(page);
    expect(errors).toEqual([]);
  });

  test('a lost connection, and too many comments', async ({ page }) => {
    const world = await openLive(page, { user: 'bob' });
    world.hub.isUp = false;
    world.hub.drop();
    await expect(page.getByText(/^Reconnecting/)).toBeVisible();
    for (let count = 0; count < 10; count++) {
      write(world, { activityId: activityId(9), by: 'bob', body: 'Again' });
    }
    await field(page).fill('One more');
    await page.getByRole('button', { name: 'Send' }).click();
    await expect(page.getByText(/Try again in 35 seconds/)).toBeVisible();
    await expectAccessible(page);
    await page.getByRole('heading', { name: 'Comments' }).evaluate((one) => one.scrollIntoView());
    await page.evaluate(() => scrollBy(0, -80));
    await shoot(page, 'comments-trouble');
  });
});

for (const [name, scenario] of [
  ['after a negotiation', { user: 'bob' }],
  ['with WebSockets alone', noNegotiation],
] as const) {
  test(`hears what others write and remove, ${name}`, async ({ page }) => {
    const asked: string[] = [];
    page.on('request', (request) => asked.push(request.url()));
    const world = await openLive(page, scenario);
    const written = write(world, { activityId: museum, by: 'tom', body: 'I am at the entrance' });
    await expect(comments(page).first()).toContainText('I am at the entrance');
    remove(world, written);
    await expect(comments(page)).toHaveCount(6);
    expect(asked.some((url) => url.includes('/negotiate'))).toBe(scenario !== noNegotiation);
  });
}

test('two open pages: one writes, the other one shows it', async ({ page, context }) => {
  const scenario = { user: 'bob' };
  const standIn = createStandIn(scenario);
  const other = await context.newPage();
  for (const one of [page, other]) {
    await open(one, `/activities/${museum}`, scenario, standIn);
    await ready(one, title);
  }
  await expect.poll(() => standIn.world.hub.hears(museum)).toBe(true);
  await field(page).fill('The doors are open');
  await field(page).press('Enter');
  await expect(comments(page).first()).toContainText('The doors are open');
  await expect(comments(page)).toHaveCount(7);
  await expect(comments(other).first()).toContainText('The doors are open');
  await expect(field(page)).toHaveValue('');
});

test('comes back after a lost connection, and finds what a lost message has told', async ({
  page,
}) => {
  await page.clock.install();
  const world = await openLive(page, { user: 'bob' });
  write(world, { activityId: museum, by: 'tom', body: 'Nobody told you', isLost: true });
  await page.clock.runFor(31_000);
  await expect(comments(page).first()).toContainText('Nobody told you');

  world.hub.isUp = false;
  world.hub.drop();
  await expect(page.getByText(/^Reconnecting/)).toBeVisible();
  write(world, { activityId: museum, by: 'tom', body: 'While you were away', isLost: true });
  // Still without a connection.
  await page.clock.runFor(6_000);
  await expect(comments(page).first()).toContainText('While you were away');
  world.hub.isUp = true;
  await page.clock.runFor(31_000);
  await expect(page.getByText(/^Reconnecting/)).toBeHidden();
  expect(world.hub.hears(museum)).toBe(true);
});

test('leads to the sign-in page when the session has ended', async ({ page }) => {
  const world = await openLive(page, { user: 'bob' });
  world.user = null;
  world.hub.drop();
  await ready(page, 'Sign in');
});

test('the field and its button stay in view above the keyboard of a phone', async ({
  page,
  viewport,
}) => {
  test.skip(viewport!.width > 500, 'only on a phone');
  await openLive(page, { user: 'bob' });
  await field(page).click();
  // The keyboard takes the lower half.
  await page.setViewportSize({ width: 360, height: 400 });
  await field(page).pressSequentially('Where are you?');
  await expect(field(page)).toBeInViewport({ ratio: 1 });
  await expect(page.getByRole('button', { name: 'Send' })).toBeInViewport({ ratio: 1 });
});
