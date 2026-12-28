import { expect, type Page, test } from '@playwright/test';
import { people } from '../src/mocks/people';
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

const page = (userName: string, search = '') =>
  `/members/${people.find((one) => one.userName === userName)!.id}${search}`;
/** A dialog of Mantine is outside of every landmark, and its title is a second banner. Those are rules of good practice, not of WCAG. */
const outside = ['region', 'landmark-no-duplicate-banner', 'landmark-unique'];
const jane = 'Jane Whitfield';

checkPages([
  { name: 'member', path: page('bob'), heading: 'Bob Lindgren', scenario: { user: 'zoe' } },
  { name: 'member-own', path: page('zoe'), heading: 'Zoe', scenario: { user: 'zoe' } },
  {
    name: 'member-photos',
    path: page('jane', '?tab=photos'),
    heading: jane,
    scenario: { user: 'zoe' },
  },
  {
    name: 'member-photos-own',
    path: page('bob', '?tab=photos'),
    heading: 'Bob Lindgren',
    scenario: { user: 'bob' },
  },
  {
    name: 'member-activities',
    path: page('bob', '?tab=activities'),
    heading: 'Bob Lindgren',
    scenario: { user: 'jane' },
  },
  {
    name: 'member-followers',
    path: page('jane', '?tab=followers'),
    heading: jane,
    scenario: { user: 'bob' },
  },
  {
    name: 'member-gone',
    path: '/members/0198f000-0000-7000-8000-000000009999',
    heading: 'Member',
    scenario: { user: 'bob' },
  },
]);

/** A drawn picture, 900 by 600, as a PNG that the browser itself makes. */
async function drawing(browserPage: Page): Promise<Buffer> {
  const data = await browserPage.evaluate(() => {
    const canvas = document.createElement('canvas');
    canvas.width = 900;
    canvas.height = 600;
    const draw = canvas.getContext('2d')!;
    for (const [color, x, y, width, height] of [
      ['#d5dbe3', 0, 0, 900, 600],
      ['#4c62bd', 0, 380, 900, 220],
      ['#20a7ac', 560, 120, 160, 160],
      ['#182a73', 180, 240, 240, 300],
    ] as const) {
      draw.fillStyle = color;
      draw.fillRect(x, y, width, height);
    }
    return canvas.toDataURL('image/png').split(',')[1]!;
  });
  return Buffer.from(data, 'base64');
}

inBothThemes(() => {
  test('one photo large', async ({ page: tab }) => {
    await open(tab, page('jane', '?tab=photos'), { user: 'sam' });
    await ready(tab, jane);
    await tab.getByRole('button', { name: 'Photo 2 of Jane Whitfield' }).click();
    await expect(tab.getByRole('dialog', { name: 'Photo 2 of 12' })).toBeVisible();
    await tab.waitForTimeout(300);
    // Without scrolling, also on a low screen.
    await expect(tab.getByRole('button', { name: 'Delete' })).toBeInViewport({ ratio: 1 });
    await expectLargeTargets(tab);
    await expectNoSidewaysScroll(tab);
    await expectAccessible(tab, outside);
    await shoot(tab, 'photo-large');
    await expectRoomForWiderText(tab);
  });

  test('a new photo, moved and enlarged', async ({ page: tab }) => {
    await open(tab, page('bob', '?tab=photos'), { user: 'bob' });
    await ready(tab, 'Bob Lindgren');
    // A browser test cannot read a request with a file, so the page notes down what it puts in.
    await tab.evaluate(() => {
      const append = FormData.prototype.append as (name: string, value: string | Blob) => void;
      FormData.prototype.append = function (name: string, value: string | Blob) {
        if (typeof value === 'string') document.body.setAttribute(`data-${name}`, value);
        append.call(this, name, value);
      };
    });
    await tab
      .locator('input[type="file"]')
      .setInputFiles({ name: 'me.png', mimeType: 'image/png', buffer: await drawing(tab) });
    const dialog = tab.getByRole('dialog', { name: 'Choose the part to show' });
    const square = dialog.getByRole('group', { name: /^Position/ });
    await expect(square).toBeVisible();
    await tab.waitForTimeout(400);

    // Three steps closer, and then to the side with a finger or the mouse.
    const larger = dialog.getByRole('button', { name: 'Larger' });
    for (let step = 0; step < 3; step++) await larger.click();
    await expect(dialog.getByRole('slider', { name: 'Zoom' })).toHaveAttribute(
      'aria-valuenow',
      '1.75',
    );
    const box = (await square.boundingBox())!;
    const [x, y] = [box.x + box.width / 2, box.y + box.height / 2];
    await tab.mouse.move(x, y);
    await tab.mouse.down();
    await tab.mouse.move(x + 60, y + 20, { steps: 5 });
    await tab.mouse.up();
    await tab.waitForTimeout(200);
    await expectLargeTargets(tab);
    await expectNoSidewaysScroll(tab);
    await expectAccessible(tab, outside);
    await shoot(tab, 'photo-crop');
    await expectRoomForWiderText(tab);
    await dialog.getByRole('button', { name: 'Add photo' }).click();
    const body = tab.locator('body');
    const sent = async (name: string) => Number(await body.getAttribute(`data-${name}`));
    await expect(tab.getByText('Your photo is added.')).toBeVisible();
    await expect(tab.getByRole('button', { name: /^Photo \d of Bob/ })).toHaveCount(4);
    // 600 pixels at 1.75 times. The picture went to the right and down, so the square starts nearer to its corner than in the middle.
    expect(await sent('cropSize')).toBe(343);
    expect(await sent('cropX')).toBeLessThan((900 - 343) / 2 - 20);
    expect(await sent('cropY')).toBeLessThan((600 - 343) / 2 - 5);
  });
});

test('the picture moves under a finger', async ({ page: tab, hasTouch }) => {
  test.skip(!hasTouch, 'only where there is a touch screen');
  await open(tab, page('bob', '?tab=photos'), { user: 'bob' });
  await ready(tab, 'Bob Lindgren');
  await tab
    .locator('input[type="file"]')
    .setInputFiles({ name: 'me.png', mimeType: 'image/png', buffer: await drawing(tab) });
  const square = tab.getByRole('group', { name: /^Position/ });
  await expect(square).toBeVisible();
  await tab.waitForTimeout(400);
  const picture = square.locator('..').locator('img');
  const before = (await picture.boundingBox())!;
  const box = (await square.boundingBox())!;
  const [x, y] = [box.x + box.width / 2, box.y + box.height / 2];
  const touch = await tab.context().newCDPSession(tab);
  const send = (type: 'touchStart' | 'touchMove' | 'touchEnd', by: number) =>
    touch.send('Input.dispatchTouchEvent', {
      type,
      touchPoints: type === 'touchEnd' ? [] : [{ x: x + by, y }],
    });
  await send('touchStart', 0);
  for (const by of [10, 20, 30, 40]) await send('touchMove', by);
  await send('touchEnd', 0);
  await expect.poll(async () => (await picture.boundingBox())!.x - before.x).toBeGreaterThan(20);
});

interface Drawn {
  width: number;
  height: number;
  /** What the file says about how to turn it. 6: to the right by 90 degrees, as a phone does that was held upright. */
  orientation: number;
}

/** A JPEG whose stored left half is navy and whose right half is teal. Turned to the right, navy is at the top. */
async function photo(tab: Page, { width, height, orientation }: Drawn): Promise<Buffer> {
  const data = await tab.evaluate(
    ([width, height]) => {
      const canvas = document.createElement('canvas');
      canvas.width = width;
      canvas.height = height;
      const draw = canvas.getContext('2d')!;
      draw.fillStyle = '#182a73';
      draw.fillRect(0, 0, width, height);
      draw.fillStyle = '#20a7ac';
      draw.fillRect(width / 2, 0, width / 2, height);
      return canvas.toDataURL('image/jpeg').split(',')[1]!;
    },
    [width, height] as const,
  );
  const plain = Buffer.from(data, 'base64');
  const exif = Buffer.from(
    `ffe10022457869660000` +
      `4d4d002a00000008` +
      `0001011200030000000100` +
      `0${orientation}000000000000`,
    'hex',
  );
  return Buffer.concat([plain.subarray(0, 2), exif, plain.subarray(2)]);
}

/** Picks a file, sends it as it comes, and gives what the page has sent, read without turning it. */
async function send(tab: Page, buffer: Buffer) {
  await open(tab, page('bob', '?tab=photos'), { user: 'bob' });
  await ready(tab, 'Bob Lindgren');
  await tab.evaluate(() => {
    const append = FormData.prototype.append as (name: string, value: string | Blob) => void;
    const sent: Record<string, string | Blob> = {};
    Object.assign(window, { sent });
    FormData.prototype.append = function (name: string, value: string | Blob) {
      sent[name] = value;
      append.call(this, name, value);
    };
  });
  await tab
    .locator('input[type="file"]')
    .setInputFiles({ name: 'me.jpg', mimeType: 'image/jpeg', buffer });
  const dialog = tab.getByRole('dialog', { name: 'Choose the part to show' });
  await expect(dialog).toBeVisible();
  await tab.waitForTimeout(400);
  await dialog.getByRole('button', { name: 'Add photo' }).click();
  await expect(tab.getByText('Your photo is added.')).toBeVisible();
  return tab.evaluate(async () => {
    const { sent } = window as unknown as {
      sent: Record<'cropX' | 'cropY' | 'cropSize', string> & { file: File };
    };
    const { file, cropX, cropY, cropSize } = sent;
    const bytes = new Uint8Array(await file.arrayBuffer());
    // The size in the header of a JPEG is the one before turning. A browser only tells the one after it.
    const frame = bytes.findIndex((byte, at) => byte === 0xff && bytes[at + 1] === 0xc0);
    const header = new DataView(bytes.buffer, frame);
    const upright = await createImageBitmap(file);
    const canvas = document.createElement('canvas');
    canvas.width = upright.width;
    canvas.height = upright.height;
    const draw = canvas.getContext('2d')!;
    draw.drawImage(upright, 0, 0);
    const isTeal = (x: number, y: number) => draw.getImageData(x, y, 1, 1).data[1]! > 100;
    return {
      size: bytes.length,
      hasOrientation: new TextDecoder('latin1').decode(bytes.subarray(0, 400)).includes('Exif'),
      stored: [header.getUint16(7), header.getUint16(5)],
      isTealAtTop: isTeal(upright.width / 2, 20),
      isTealAtBottom: isTeal(upright.width / 2, upright.height - 20),
      square: [cropX, cropY, cropSize].map(Number),
    };
  });
}

test.describe('a photo from a phone that was held upright', () => {
  test('is made smaller when it has too many pixels, and turned once', async ({ page: tab }) => {
    await open(tab, '/activities', { user: 'bob' });
    const sent = await send(tab, await photo(tab, { width: 5000, height: 3400, orientation: 6 }));
    expect(sent).toMatchObject({
      // 3400 by 5000 upright.
      stored: [1741, 2560],
      hasOrientation: false,
      isTealAtTop: false,
      isTealAtBottom: true,
      square: [0, 410, 1741],
    });
  });

  test('stays as it is when it is small enough', async ({ page: tab }) => {
    await open(tab, '/activities', { user: 'bob' });
    const file = await photo(tab, { width: 1200, height: 800, orientation: 6 });
    expect(await send(tab, file)).toMatchObject({
      size: file.length,
      stored: [1200, 800],
      hasOrientation: true,
      isTealAtTop: false,
      isTealAtBottom: true,
      // In pixels of the upright picture, as the contract says.
      square: [0, 200, 800],
    });
  });
});
