import { act, fireEvent, screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AppError } from '../../api/app-error';
import { photosDelete } from '../../api/generated';
import { people } from '../../mocks/people';
import { openApp } from '../../mocks/render';

/**
 * Vitest cannot read a file of jsdom, so no request with one leaves a unit test. The browser tests send it, and check which square it is:
 * jsdom has no sizes either.
 */
const upload = vi.hoisted(() => vi.fn());
vi.mock('../../api/generated', async (original) => ({
  ...(await original<object>()),
  photosUpload: upload,
}));

const page = (userName: string) =>
  `/members/${people.find((one) => one.userName === userName)!.id}?tab=photos`;
const thumbs = () => screen.findAllByRole('button', { name: /^Photo \d+ of / });
const png = (name = 'me.png') => new File(['picture'], name, { type: 'image/png' });

beforeEach(() => {
  // jsdom has no addresses for files.
  URL.createObjectURL = vi.fn(() => 'blob:picture');
  URL.revokeObjectURL = vi.fn();
});

/** jsdom loads no pictures, so the test says how large it is. */
async function pick(user: ReturnType<typeof openApp>['user'], width: number, height: number) {
  await screen.findByRole('button', { name: 'Add a photo' });
  await user.upload(document.querySelector<HTMLInputElement>('input[type="file"]')!, png());
  await screen.findByRole('dialog', { name: 'Choose the part to show' });
  const image = document.querySelector<HTMLImageElement>('img[src="blob:picture"]')!;
  Object.defineProperties(image, {
    naturalWidth: { value: width },
    naturalHeight: { value: height },
    offsetWidth: { value: 300 },
    offsetHeight: { value: (300 * height) / width },
  });
  act(() => void fireEvent.load(image));
}

describe('the photos of a member', () => {
  it('opens one large and goes through them in a circle', async () => {
    const { user } = openApp(page('bob'), { user: 'zoe' });
    await user.click((await thumbs())[2]!);
    const dialog = within(await screen.findByRole('dialog', { name: 'Photo 3 of 3' }));
    await user.click(dialog.getByRole('button', { name: 'Next photo' }));
    expect(await screen.findByRole('dialog', { name: 'Photo 1 of 3' })).toBeInTheDocument();
    expect(dialog.getByRole('button', { name: 'Report this photo' })).toBeInTheDocument();
    expect(dialog.queryByRole('button', { name: /Delete|main/ })).not.toBeInTheDocument();
  });

  it('makes another one the main photo', async () => {
    const { user } = openApp(page('bob'), { user: 'bob' });
    await user.click((await thumbs())[1]!);
    await user.click(await screen.findByRole('button', { name: 'Use as main photo' }));
    expect(await screen.findByText('This is your main photo now.')).toBeInTheDocument();
    expect(screen.getByRole('dialog', { name: 'Photo 1 of 3' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Use as main photo' })).not.toBeInTheDocument();
  });

  it.each(['bob', 'sam'])('lets %s delete one after a question', async (name) => {
    const { user } = openApp(page('bob'), { user: name });
    await user.click((await thumbs())[0]!);
    await user.click(await screen.findByRole('button', { name: 'Delete' }));
    const question = within(await screen.findByRole('dialog', { name: 'Delete this photo?' }));
    await user.click(question.getByRole('button', { name: 'Delete photo' }));
    expect(await screen.findByText('The photo is deleted.')).toBeInTheDocument();
    const [first, ...others] = await thumbs();
    expect(others).toHaveLength(1);
    await waitFor(() => expect(first).toHaveFocus());
  });

  it('takes a photo away that somebody else has deleted', async () => {
    const { user, client } = openApp(page('bob'), { user: 'bob' });
    await user.click((await thumbs())[2]!);
    await photosDelete({ path: { id: 'photo-3-of-bob' } });
    await user.click(await screen.findByRole('button', { name: 'Use as main photo' }));
    expect(await screen.findByText('This photo is no longer here.')).toBeInTheDocument();
    await waitFor(() => expect(client.isFetching()).toBe(0));
    expect(await thumbs()).toHaveLength(2);
    expect(screen.queryByRole('dialog', { name: /^Photo/ })).not.toBeInTheDocument();
  });

  it('shows a sign where a photo does not load', async () => {
    openApp(page('bob'), { user: 'zoe' });
    const [first] = await thumbs();
    fireEvent.error(within(first!).getByRole('img'));
    expect(
      within(first!).getByRole('img', { name: 'Photo 1 of Bob Lindgren, not available' }),
    ).toBeInTheDocument();
  });
});

describe('adding a photo', () => {
  it('sends the file, and closes', async () => {
    upload.mockResolvedValue(undefined);
    const { user } = openApp(page('bob'), { user: 'bob' });
    await pick(user, 1200, 800);
    await user.click(screen.getByRole('button', { name: 'Add photo' }));
    expect(await screen.findByText('Your photo is added.')).toBeInTheDocument();
    expect(upload.mock.lastCall![0].body.file).toHaveProperty('name', 'me.png');
    expect(screen.queryByRole('dialog', { name: /Choose/ })).not.toBeInTheDocument();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:picture');
  });

  it('keeps the picture when the server refuses it, so that nobody has to choose again', async () => {
    const message = 'A picture can have up to 16 million pixels.';
    upload.mockRejectedValue(new AppError('invalid', { message, code: 'PhotoTooManyPixels' }));
    const { user } = openApp(page('bob'), { user: 'bob' });
    await pick(user, 9000, 6000);
    await user.click(screen.getByRole('button', { name: 'Add photo' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(message);
    expect(screen.getByRole('dialog', { name: 'Choose the part to show' })).toBeInTheDocument();
  });

  it('refuses a picture that is too small', async () => {
    const { user } = openApp(page('bob'), { user: 'bob' });
    await pick(user, 640, 150);
    expect(await screen.findByRole('alert')).toHaveTextContent('This picture is too small.');
  });

  it('refuses a file of another kind without opening it', async () => {
    const { user } = openApp(page('bob'), { user: 'bob' });
    const place = (await screen.findByRole('button', { name: 'Add a photo' })).parentElement!;
    fireEvent.drop(place, {
      dataTransfer: { files: [new File(['x'], 'list.pdf', { type: 'application/pdf' })] },
    });
    expect(await screen.findByRole('alert')).toHaveTextContent('Choose a JPEG, PNG or WebP');
    expect(URL.createObjectURL).not.toHaveBeenCalled();
    await user.tab();
  });

  it('is not offered when there are as many as there can be', async () => {
    openApp(page('jane'), {
      user: 'jane',
      app: { photos: { maxPhotos: 12, maxUploadBytes: 10_485_760 } },
    });
    expect(await screen.findByText(/^You have 12 photos/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Add a photo' })).not.toBeInTheDocument();
  });
});
