import { expect, type Locator, test } from '@playwright/test';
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

const path = '/parts/';
const heading = 'Shared parts';
/** What Mantine opens at the end of the document is outside of every landmark. That is a rule of good practice, not of WCAG. */
const outside = ['region'];

/** A click and the Escape key in one task, sooner than anything can render. */
function clickAndEscape(button: Locator, order: 'click first' | 'Escape first' = 'click first') {
  return button.evaluate((one: HTMLElement, order) => {
    const steps = [
      () => one.click(),
      () => one.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true })),
    ];
    for (const step of order === 'click first' ? steps : steps.reverse()) step();
  }, order);
}

checkPages([{ name: 'parts', path, heading, scenario: { user: 'ava' } }]);

inBothThemes(() => {
  test.beforeEach(async ({ page }) => {
    await open(page, path, { user: 'ava' });
    await ready(page, heading);
  });

  test('all of them, as a picture', async ({ page }) => {
    await shoot(page, 'parts-all', { whole: true });
  });

  test('the text of a button is in its middle, and it can have two lines', async ({ page }) => {
    // One is a button and one is a link, which browsers lay out differently.
    for (const button of [
      page.getByRole('button', { name: 'Show more' }),
      page.getByRole('link', { name: 'Link as a button' }),
    ]) {
      const heights: number[] = [];
      for (const width of ['auto', '6rem']) {
        const { height, above, below } = await button.evaluate((one, width) => {
          one.style.width = width;
          const text = document.createRange();
          text.selectNodeContents(one.querySelector('.mantine-Button-label')!);
          const [inside, around] = [text.getBoundingClientRect(), one.getBoundingClientRect()];
          return {
            height: around.height,
            above: inside.top - around.top,
            below: around.bottom - inside.bottom,
          };
        }, width);
        expect(Math.abs(above - below)).toBeLessThan(2);
        heights.push(height);
      }
      expect(heights[0]).toBe(44);
      expect(heights[1]).toBeGreaterThan(50);
    }
  });

  test('a question before something is deleted', async ({ page }) => {
    const ask = page.getByRole('button', { name: 'Ask' });
    await ask.click();
    const dialog = page.getByRole('dialog', { name: 'Delete “Museum night”?' });
    await expect(dialog).toBeVisible();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectAccessible(page, outside);
    await shoot(page, 'confirm');
    await expectRoomForWiderText(page);
    await page.keyboard.press('Escape');
    await expect(page.getByText('Answer: no')).toBeVisible();
    await expect(ask).toBeFocused();
    await ask.click();
    // The first answer counts.
    await clickAndEscape(dialog.getByRole('button', { name: 'Delete activity' }));
    await expect(page.getByText('Answer: yes')).toBeVisible();
    await ask.click();
    await clickAndEscape(dialog.getByRole('button', { name: 'Delete activity' }), 'Escape first');
    await expect(page.getByText('Answer: no')).toBeVisible();
  });

  test('a dialog', async ({ page }) => {
    await page.getByRole('button', { name: 'Open dialog' }).click();
    await expect(page.getByLabel('What is wrong?')).toBeFocused();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectAccessible(page, outside);
    await shoot(page, 'dialog');
    await expectRoomForWiderText(page);
  });

  test('messages', async ({ page }) => {
    await page.getByRole('button', { name: 'Say done' }).click();
    await page.getByRole('button', { name: 'Say failed' }).click();
    await expect(page.getByText('Request number:').first()).toBeVisible();
    await page.waitForTimeout(400);
    await expectLargeTargets(page);
    await expectAccessible(page, outside);
    await shoot(page, 'messages');
    await expectRoomForWiderText(page);
  });

  test('a form with mistakes, and the date and time', async ({ page }) => {
    await page.getByRole('button', { name: 'Save' }).last().click();
    await expect(page.getByLabel('Title')).toBeFocused();
    await expectAccessible(page);
    await shoot(page, 'form-mistakes');
    await page.getByRole('button', { name: 'Start' }).click();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'date-and-time');

    await page.getByRole('button', { name: '14 January 2027' }).last().click();
    await page
      .getByRole('textbox', { name: 'Hours' })
      .or(page.getByRole('spinbutton', { name: 'Hours' }))
      .click();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'time');
    await expectRoomForWiderText(page);
    await page.getByRole('button', { name: '07', exact: true }).first().click();
    await page.getByRole('button', { name: '30', exact: true }).last().click();
    await page.getByRole('button', { name: 'PM', exact: true }).click();
    await page.getByRole('button', { name: 'Use this time' }).click();
    await expect(page.getByRole('button', { name: 'Start' })).toHaveText(
      'Thu, Jan 14, 2027 7:30 PM',
    );
  });

  test('activities and members, and a report', async ({ page }) => {
    const part = page.locator('section', {
      has: page.getByRole('heading', { name: 'Activities and members' }),
    });
    await shoot(page, 'cards', { part });
    await part.getByRole('button', { name: 'Follow Tom Adeyemi', exact: true }).click();

    await part.getByRole('button', { name: 'Report this activity' }).click();
    const dialog = page.getByRole('dialog', { name: 'Report this activity' });
    await dialog.getByRole('button', { name: 'Send report' }).click();
    await expect(dialog.getByRole('radio', { name: 'Spam or advertising' })).toBeFocused();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'report-dialog');
    await expectRoomForWiderText(page);
    await dialog.getByText('Something else').click();
    await page.route('**/api/reports', async (route) => {
      await new Promise((resolve) => setTimeout(resolve, 1000));
      await route.fallback();
    });
    await clickAndEscape(dialog.getByRole('button', { name: 'Send report' }));
    await page.waitForTimeout(500);
    await expect(dialog).toBeVisible();
    await expect(page.getByText('Thank you. A moderator will look at it.')).toBeVisible();
  });

  test('permissions, with the keyboard and with a finger', async ({ page }) => {
    const matrix = page.locator('section', {
      has: page.getByRole('heading', { name: 'Permissions' }),
    });
    const box = (name: string) => matrix.getByRole('checkbox', { name });
    await expect(box('Basic access')).toBeDisabled();
    await box('See users').focus();
    await page.keyboard.press('Tab');
    await expect(box('Manage users')).toBeFocused();
    await page.keyboard.press('Space');
    await expect(box('See users')).toBeChecked();
    // The whole row can be pressed, also its sentence.
    await matrix.getByText(/^Do everything/).click();
    await expect(box('Moderator')).toBeChecked();
    await box('Status').press('Space');
    await expect(box('Administrator')).not.toBeChecked();
    await expect(box('Moderator')).toBeChecked();
    await expectAccessible(page);
    await shoot(page, 'permissions', { part: matrix });

    await matrix.getByRole('button', { name: 'Open them in a dialog' }).click();
    const dialog = page.getByRole('dialog', { name: 'Permissions of Ida Novak' });
    await expect(dialog.getByRole('checkbox', { name: 'Audit' })).toBeChecked();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectNoSidewaysScroll(page);
    await expectAccessible(page, outside);
    await shoot(page, 'permissions-dialog');
  });

  test('a list to choose from', async ({ page }) => {
    await page.getByRole('combobox', { name: 'Time zone' }).click();
    await expect(page.getByRole('option', { name: 'Asia/Tokyo' })).toBeVisible();
    await page.waitForTimeout(300);
    await expectLargeTargets(page);
    await expectAccessible(page, outside);
    await shoot(page, 'select');
  });
});
