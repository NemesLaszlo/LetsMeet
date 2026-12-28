import { TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { useQuery } from '@tanstack/react-query';
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { AppError } from '../api/app-error';
import { show } from '../mocks/render';
import { confirm } from './confirm';
import { DataTable } from './data-table';
import { Form } from './form/form';
import { MemberAvatar } from './member/member-avatar';
import { Pager } from './pager';
import { QueryView } from './states/query-view';
import { useAction } from './use-action';

describe('Form', () => {
  function Example({ send }: { send: () => Promise<unknown> }) {
    const form = useForm({ initialValues: { name: 'Ana' } });
    return (
      <Form form={form} send={send} submitLabel="Save">
        <TextInput label="Name" required {...form.getInputProps('name')} />
      </Form>
    );
  }

  it('sends once, however often it is pressed, and keeps the focus on the button', async () => {
    let finish: () => void = vi.fn();
    const send = vi.fn(() => new Promise<void>((resolve) => (finish = resolve)));
    const { user } = show(<Example send={send} />);
    const button = screen.getByRole('button', { name: 'Save' });
    await user.dblClick(button);
    await user.click(button);
    expect(send).toHaveBeenCalledTimes(1);
    expect(button).toHaveFocus();
    await act(async () => finish());
    await user.click(button);
    expect(send).toHaveBeenCalledTimes(2);
  });

  it('sends again after a refusal, and announces the same one again', async () => {
    const send = vi.fn(() => Promise.reject(new AppError('conflict')));
    const { user } = show(<Example send={send} />);
    await user.click(screen.getByRole('button', { name: 'Save' }));
    const first = await screen.findByRole('alert');
    await user.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(screen.getByRole('alert')).not.toBe(first));
    expect(send).toHaveBeenCalledTimes(2);
  });

  it('puts no star at a label, and never lets the browser check the fields', () => {
    show(<Example send={() => Promise.resolve()} />);
    expect(screen.getByText('Name').textContent).toBe('Name');
    expect(document.querySelector('form')).toHaveAttribute('novalidate');
  });
});

describe('QueryView', () => {
  function Example({ load }: { load: () => Promise<string> }) {
    const query = useQuery({ queryKey: ['example'], queryFn: load });
    return (
      <QueryView query={query} loading={<i>skeleton</i>}>
        {(text) => <p>{text}</p>}
      </QueryView>
    );
  }

  it('shows the skeleton and tells a screen reader', () => {
    show(<Example load={() => new Promise<string>(vi.fn())} />);
    expect(screen.getByRole('status')).toHaveTextContent('Loading');
    expect(screen.getByText('skeleton')).toBeInTheDocument();
  });

  it('keeps the old content with a note when loading again fails', async () => {
    const load = vi.fn<() => Promise<string>>().mockResolvedValueOnce('old');
    const { client } = show(<Example load={load} />);
    await screen.findByText('old');
    load.mockRejectedValueOnce(new AppError('offline'));
    await act(() => client.refetchQueries());
    expect(await screen.findByText(/may be out of date/)).toBeInTheDocument();
    expect(screen.getByText('old')).toBeInTheDocument();
  });

  it('takes away what is gone', async () => {
    const load = vi.fn<() => Promise<string>>().mockResolvedValueOnce('old');
    const { client } = show(<Example load={load} />);
    await screen.findByText('old');
    load.mockRejectedValueOnce(new AppError('notFound', { message: 'It is no longer available.' }));
    await act(() => client.refetchQueries());
    expect(await screen.findByText('It is no longer available.')).toBeInTheDocument();
    expect(screen.queryByText('old')).not.toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});

it('useAction ignores more clicks while it runs, and shows what failed', async () => {
  let fail: (error: Error) => void = vi.fn();
  const join = vi.fn(() => new Promise<void>((_, reject) => (fail = reject)));
  function Example() {
    const { run, busy } = useAction(join);
    return (
      <span role="button" onClick={() => void run()}>
        {busy ? 'busy' : 'Join'}
      </span>
    );
  }
  show(<Example />);
  const button = screen.getByRole('button');
  // Two clicks before the page is drawn again.
  act(() => {
    fireEvent.click(button);
    fireEvent.click(button);
  });
  expect(join).toHaveBeenCalledTimes(1);
  expect(button).toHaveTextContent('busy');
  await act(async () => fail(new AppError('conflict', { message: 'It has started.' })));
  expect(await screen.findByText('It has started.')).toBeInTheDocument();
  expect(button).toHaveTextContent('Join');
});

describe('Pager', () => {
  const pager = <Pager total={45} pageSize={20} />;

  it('is hidden when everything fits on one page', () => {
    show(<Pager total={20} pageSize={20} />);
    expect(screen.queryByRole('navigation')).not.toBeInTheDocument();
  });

  it('keeps the page in the address, next to the filters', async () => {
    const { user, address } = show(pager, { path: '/list?state=Open' });
    await user.click(screen.getByRole('button', { name: 'Next' }));
    expect(address()).toBe('/list?state=Open&page=2');
    await user.click(screen.getByRole('button', { name: 'Previous' }));
    expect(address()).toBe('/list?state=Open');
  });

  it.each(['9', '3'])('page %s leads to the last page, which keeps the focus', async (page) => {
    const { user, address } = show(pager, { path: `/list?page=${page}` });
    await waitFor(() => expect(address()).toBe('/list?page=3'));
    const next = screen.getByRole('button', { name: 'Next' });
    await user.click(next);
    expect(address()).toBe('/list?page=3');
    expect(next).toHaveFocus();
  });

  it.each(['0', '-1', 'x', '1.5'])('reads page=%s as the first one', (page) => {
    show(pager, { path: `/list?page=${page}` });
    expect(screen.getByRole('status')).toHaveTextContent('Page 1 of 3');
  });
});

describe('MemberAvatar', () => {
  it.each([
    ['Ava Moreno', 'AM'],
    ['ava', 'A'],
    ['Élodie van der Berg', 'ÉB'],
    ['CORP\\anna', 'C'],
    ['  ', '?'],
  ])('%s without a photo is %s', (name, letters) => {
    show(<MemberAvatar name={name} photoId={null} />);
    expect(screen.getByText(letters)).toBeInTheDocument();
  });

  it('shows the letters when the photo is gone', () => {
    show(<MemberAvatar name="Ava Moreno" photoId="p1" />);
    const photo = document.querySelector('img')!;
    expect(photo).toHaveAttribute('src', '/api/photos/p1/thumb');
    fireEvent.error(photo);
    expect(screen.getByText('AM')).toBeInTheDocument();
  });
});

it('DataTable is a table, and a card for each row on a phone', () => {
  const table = (
    <DataTable
      label="Users"
      rows={[{ name: 'Ava', holds: 'Everything' }]}
      id={({ name }) => name}
      columns={[
        { label: 'Name', show: ({ name }) => name },
        { label: 'Permission', show: ({ holds }) => holds },
      ]}
    />
  );
  show(table);
  expect(screen.getByRole('table', { name: 'Users' })).toBeInTheDocument();

  const { matchMedia } = window;
  window.matchMedia = (query) => ({ ...matchMedia(query), matches: true });
  show(table);
  window.matchMedia = matchMedia;
  expect(screen.getByRole('list', { name: 'Users' })).toHaveTextContent('AvaPermissionEverything');
});

it('confirm resolves to true only with its button', async () => {
  const { user } = show(<p>page</p>);
  const question = { title: 'Delete it?', text: 'It is gone then.', confirm: 'Delete' };
  let answer = confirm(question);
  await user.click(
    within(await screen.findByRole('dialog')).getByRole('button', { name: 'Close' }),
  );
  await expect(answer).resolves.toBe(false);
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  answer = confirm(question);
  await user.click(
    within(await screen.findByRole('dialog')).getByRole('button', { name: 'Delete' }),
  );
  await expect(answer).resolves.toBe(true);
});
