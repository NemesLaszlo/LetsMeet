import { screen, waitFor, within } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { expect, it, vi } from 'vitest';
import { refuse } from '../mocks/answers';
import { show } from '../mocks/render';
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
