import { act, screen, waitFor, within } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it, vi } from 'vitest';
import { refuse } from '../mocks/answers';
import { activityId } from '../mocks/demo/activities';
import { openApp, show } from '../mocks/render';
import { mockServer } from '../mocks/test-setup';
import { ReportButton } from './report-dialog';

async function openDialog() {
  const shown = show(<ReportButton kind="Activity" targetId="1" name="this activity" />, {
    user: 'bob',
  });
  await shown.user.click(screen.getByRole('button', { name: 'Report this activity' }));
  const dialog = within(await screen.findByRole('dialog', { name: 'Report this activity' }));
  return { ...shown, dialog };
}

it('sends the reason and the text, says thank you and closes', async () => {
  const { user, dialog } = await openDialog();
  const sent = vi.fn();
  mockServer.use(
    http.post('*/api/reports', async ({ request }) => {
      sent(await request.json());
      return HttpResponse.json({ id: '9' }, { status: 201 });
    }),
  );
  await user.click(dialog.getByRole('radio', { name: 'Spam or advertising' }));
  await user.type(dialog.getByRole('textbox'), '  The same text again. ');
  await user.click(dialog.getByRole('button', { name: 'Send report' }));

  expect(await screen.findByText('Thank you. A moderator will look at it.')).toBeInTheDocument();
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  expect(sent).toHaveBeenCalledExactlyOnceWith({
    kind: 'Activity',
    targetId: '1',
    reason: 'Spam',
    text: 'The same text again.',
  });
});

it('needs a reason, and leads to the choices', async () => {
  const { user, dialog } = await openDialog();
  await user.click(dialog.getByRole('button', { name: 'Send report' }));
  expect(await dialog.findByText('Choose a reason.')).toBeInTheDocument();
  await waitFor(() =>
    expect(dialog.getByRole('radio', { name: 'Spam or advertising' })).toHaveFocus(),
  );
});

it('stays open with the text when the server refuses', async () => {
  const { user, dialog } = await openDialog();
  mockServer.use(
    http.post('*/api/reports', () =>
      refuse(429, 'TooManyReports', 'You have sent many reports today. Try again tomorrow.'),
    ),
  );
  await user.click(dialog.getByRole('radio', { name: 'Something else' }));
  await user.type(dialog.getByRole('textbox'), 'My text');
  await user.click(dialog.getByRole('button', { name: 'Send report' }));
  expect(await dialog.findByRole('alert')).toHaveTextContent('You have sent many reports today.');
  expect(dialog.getByRole('textbox')).toHaveValue('My text');
});

describe('while it is being sent', () => {
  /** The server answers when the returned function is called. */
  function hold(answer: () => Response) {
    let release!: () => void;
    const held = new Promise<void>((resolve) => (release = resolve));
    mockServer.use(http.post('*/api/reports', () => held.then(answer)));
    return release;
  }
  const stored = () => HttpResponse.json({ id: '9' }, { status: 201 });
  const refused = () => refuse(429, 'TooManyReports', 'Try again tomorrow.');

  const press = (name: string) => (dialog: HTMLElement) =>
    within(dialog).getByRole('button', { name }).click();
  const escape = (dialog: HTMLElement) =>
    void dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));

  it.each([
    ['Escape', escape],
    ['the cross', press('Close')],
    ['Cancel', press('Cancel')],
  ])('%s right after the click does not close it, so the refusal is seen', async (_, close) => {
    const { user, dialog } = await openDialog();
    const release = hold(refused);
    await user.click(dialog.getByRole('radio', { name: 'Spam or advertising' }));
    // Both in one task, so that nothing can render in between.
    act(() => {
      press('Send report')(screen.getByRole('dialog'));
      close(screen.getByRole('dialog'));
    });
    // Longer than the dialog needs to disappear.
    await act(() => new Promise((resolve) => setTimeout(resolve, 400)));
    expect(screen.getByRole('dialog')).toBeInTheDocument();
    release();
    expect(await dialog.findByRole('alert')).toHaveTextContent('Try again tomorrow.');
    await user.keyboard('{Escape}');
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('the button keeps its name, and a screen reader hears that it is sending', async () => {
    const { user, dialog } = await openDialog();
    const release = hold(stored);
    await user.click(dialog.getByRole('radio', { name: 'Spam or advertising' }));
    await user.click(dialog.getByRole('button', { name: 'Send report' }));
    await waitFor(() => expect(dialog.getByRole('status')).toHaveTextContent('Sending…'));
    expect(dialog.getByRole('button', { name: 'Send report' })).toHaveAttribute(
      'aria-disabled',
      'true',
    );
    release();
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it.each([
    ['thanks', stored, 'Thank you. A moderator will look at it.'],
    ['a refusal', refused, 'Try again tomorrow.'],
  ])('says %s also when somebody has left the page', async (_, answer, text) => {
    const { user, router } = openApp(`/activities/${activityId(3)}`, { user: 'zoe' });
    const release = hold(answer);
    await user.click(await screen.findByRole('button', { name: /^Report “Museum night”/ }));
    await user.click(await screen.findByRole('radio', { name: 'Spam or advertising' }));
    await user.click(screen.getByRole('button', { name: 'Send report' }));
    await act(() => router.navigate('/activities'));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    release();
    expect(await screen.findByText(text)).toBeInTheDocument();
  });
});
