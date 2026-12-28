import AxeBuilder from '@axe-core/playwright';
import { expect, type Locator, type Page, test } from '@playwright/test';
import { getResponse } from 'msw';
import { join } from 'node:path';
import { createStandIn } from '../src/mocks/handlers';
import type { Scenario } from '../src/mocks/scenario';

/**
 * Opens a page with the stand-in for the server behind it, the same one that the unit tests use. Two pages with the same one talk to one
 * server.
 */
export async function open(
  page: Page,
  path: string,
  scenario: Scenario = {},
  { handlers, world } = createStandIn(scenario),
): Promise<void> {
  await page.routeWebSocket(/\/hubs\//, (socket) => {
    const { receive, closed } = world.hub.connect({
      send: (text) => socket.send(text),
      close: () => void socket.close(),
    });
    socket.onMessage((text) => receive(String(text)));
    socket.onClose(closed);
  });
  await page.route(/\/(api|hubs)\//, async (route) => {
    const sent = route.request();
    const answer = await getResponse(
      handlers,
      new Request(sent.url(), {
        method: sent.method(),
        headers: sent.headers(),
        body: sent.postDataBuffer() as BodyInit | null,
      }),
    );
    if (!answer || answer.type === 'error') return route.abort();
    return route.fulfill({
      status: answer.status,
      headers: Object.fromEntries(answer.headers),
      body: Buffer.from(await answer.arrayBuffer()),
    });
  });
  await page.goto(path);
}

/** Collects every error of the page, for example something that the Content-Security-Policy blocks. */
export function collectErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('console', (message) => {
    // The browser itself writes a line for each refused request. The page has to deal with those, and other tests check that it does.
    const isAnswer = message.text().startsWith('Failed to load resource');
    if (message.type() === 'error' && !(isAnswer && message.location().url.includes('/api/'))) {
      errors.push(message.text());
    }
  });
  page.on('pageerror', (error) => errors.push(error.message));
  return errors;
}

/** Waits until the page shows its heading, its data and the pictures in view, and until short animations are over. */
export async function ready(page: Page, heading: string): Promise<void> {
  await expect(page.getByRole('heading', { level: 1, name: heading, exact: true })).toBeVisible();
  await expect(page.locator('[aria-busy="true"]')).toHaveCount(0);
  await picturesLoaded(page);
  await page.waitForTimeout(300);
}

/** Pictures below the screen load only when somebody scrolls to them. */
async function picturesLoaded(page: Page): Promise<void> {
  await page.waitForFunction(() =>
    [...document.images].every(
      (image) =>
        image.complete ||
        !image.checkVisibility() ||
        image.getBoundingClientRect().top > innerHeight,
    ),
  );
}

/** Nothing may be wider than the screen. */
export async function expectNoSidewaysScroll(page: Page): Promise<void> {
  const tooWide = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  );
  expect(tooWide, 'pixels that are wider than the screen').toBe(0);
}

/**
 * The system font of another computer can have wider letters, and people can set more space between them. The pages have to hold with the
 * spacing that WCAG names for it (1.4.12): nothing gets wider than the screen, and no text is cut off. Leaves the page that way, so it comes
 * last.
 */
export async function expectRoomForWiderText(page: Page): Promise<void> {
  await page.evaluate(() => {
    // Not a <style> element, so that it works with every Content-Security-Policy.
    const wider = new CSSStyleSheet();
    // The font of Windows is narrow. On another computer it can be as wide as these two.
    wider.replaceSync(`* {
      font-family: 'DejaVu Sans', Verdana, sans-serif !important;
      letter-spacing: 0.12em !important;
      word-spacing: 0.16em !important;
    }`);
    document.adoptedStyleSheets.push(wider);
  });
  await expectNoSidewaysScroll(page);
  const cutOff = () =>
    page.evaluate(() => {
      const found = new Set<string>();
      const texts = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
      const range = document.createRange();
      while (texts.nextNode()) {
        const parent = texts.currentNode.parentElement!;
        if (!texts.currentNode.textContent?.trim() || !parent.checkVisibility()) continue;
        range.selectNodeContents(texts.currentNode);
        const text = range.getBoundingClientRect();
        // Everything around it that hides what does not fit, and every button, which a text must not leave.
        for (let box: HTMLElement | null = parent; box; box = box.parentElement) {
          const { overflowX, textOverflow, position } = getComputedStyle(box);
          const { left, right, width } = box.getBoundingClientRect();
          // Hidden on purpose, for screen readers only.
          if (width <= 1 || textOverflow === 'ellipsis' || overflowX === 'auto') break;
          const holds =
            ['hidden', 'clip'].includes(overflowX) || box.matches('button, a.mantine-Button-root');
          if (holds && (text.right > right + 1 || text.left < left - 1)) {
            found.add(
              `"${texts.currentNode.textContent.trim()}" in ${box.localName}.${box.className}`,
            );
          }
          if (position === 'fixed') break;
        }
      }
      return [...found];
    });
  // A slow computer may still be at the layout of the last change.
  await expect.poll(cutOff, 'texts that are cut off').toEqual([]);
}

/**
 * Everything that can be pressed is at least 44 pixels wide and high. A field counts together with its label. A link inside a sentence is
 * left out, as in WCAG.
 */
export async function expectLargeTargets(page: Page): Promise<void> {
  const small = await page.evaluate(() => {
    const controls = document.querySelectorAll<HTMLElement>(
      'a[href], button, input, textarea, select, [role="button"], [role^="menuitem"], [role="option"], [role="tab"], [role="switch"]',
    );
    return [...controls]
      .filter((element) => element.checkVisibility({ visibilityProperty: true }))
      .filter((element) => getComputedStyle(element).display !== 'inline')
      .map((element) => {
        const labels = [...((element as HTMLInputElement).labels ?? [])];
        // The frame of a password field is around the field and its button.
        const frame = element.closest('.mantine-PasswordInput-input');
        const field = element.localName === 'input' && frame ? frame : element;
        const boxes = [field, ...labels].map((one) => one.getBoundingClientRect());
        const width = Math.max(...boxes.map((box) => box.width));
        const height = Math.max(...boxes.map((box) => box.height));
        const name = element.ariaLabel ?? element.textContent ?? '';
        return { name: `${element.localName} "${name || element.id}"`, width, height };
      })
      .filter(({ width, height }) => width > 0 && (width < 43.5 || height < 43.5))
      .map(({ name, width, height }) => `${name}: ${Math.round(width)} by ${Math.round(height)}`);
  });
  expect(small, 'targets below 44 pixels').toEqual([]);
}

/**
 * The header stays at the top while a page is scrolled. Buttons that are behind it count as too small for axe, and which ones are there depends on
 * the font. Not pinned, the header keeps its place in the page and covers nothing.
 */
async function pinHeader(page: Page, isPinned: boolean): Promise<void> {
  await page.locator('body').evaluate(
    (body, position) => {
      const header = body.querySelector<HTMLElement>('header');
      if (header) header.style.position = position;
    },
    isPinned ? '' : 'relative',
  );
}

/** No finding of axe, in the rules of WCAG 2.2 AA and in those of good practice. */
export async function expectAccessible(page: Page, skippedRules: string[] = []): Promise<void> {
  await pinHeader(page, false);
  const { violations } = await new AxeBuilder({ page })
    .disableRules(skippedRules)
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'])
    .analyze();
  await pinHeader(page, true);
  const found = violations.map(
    ({ id, nodes }) => `${id}: ${nodes.map(({ target }) => target.join(' ')).join(' | ')}`,
  );
  expect(found).toEqual([]);
}

/** Writes a picture when SCREENSHOTS names a folder. `whole` takes the page down to its end, `part` only this part of it. */
export async function shoot(
  page: Page,
  name: string,
  { whole = false, part }: { whole?: boolean; part?: Locator } = {},
): Promise<void> {
  const folder = process.env.SCREENSHOTS;
  if (!folder) return;
  if (whole) await showEverything(page);
  await picturesLoaded(page);
  const { project } = test.info();
  const theme = test.info().titlePath.includes('dark') ? 'dark' : 'light';
  await (part ?? page).screenshot({
    path: join(folder, `${name}-${project.name}-${theme}.png`),
    animations: 'disabled',
  });
}

/** Makes the window as high as the page, so that nothing is below the edge or behind the header. */
export async function showEverything(page: Page): Promise<void> {
  const { width, height } = page.viewportSize() ?? { width: 0, height: 0 };
  const needed = await page.evaluate(() => document.documentElement.scrollHeight);
  await page.setViewportSize({ width, height: Math.max(height, needed) });
}

/** Runs the same tests in light and in dark. */
export function inBothThemes(tests: () => void): void {
  for (const theme of ['light', 'dark'] as const) {
    test.describe(theme, () => {
      test.use({ colorScheme: theme });
      tests();
    });
  }
}

export interface CheckedPage {
  /** The name of the test and of the pictures. */
  name: string;
  path: string;
  /** The text of its one main heading. */
  heading: string;
  scenario?: Scenario;
}

/**
 * What every page has to pass, in both themes and at every size: its heading, no error in the console, nothing wider than the screen, large
 * targets, no finding of axe, and room for wider text. It also takes the pictures.
 */
export function checkPages(pages: CheckedPage[]): void {
  inBothThemes(() => {
    for (const { name, path, heading, scenario } of pages) {
      test(name, async ({ page }) => {
        const errors = collectErrors(page);
        await open(page, path, scenario);
        await ready(page, heading);
        await shoot(page, name);
        await showEverything(page);
        await expectNoSidewaysScroll(page);
        await expectLargeTargets(page);
        await expectAccessible(page);
        await expectRoomForWiderText(page);
        expect(errors).toEqual([]);
      });
    }
  });
}
