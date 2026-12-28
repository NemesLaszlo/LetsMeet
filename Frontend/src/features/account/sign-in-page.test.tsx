import { screen, waitFor } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it, vi } from 'vitest';
import { refuse } from '../../mocks/answers';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';

const password = () => screen.getByLabelText('Password', { selector: 'input' });
const everyMethod = { directory: true, windows: true, providers: ['microsoft', 'google', 'okta'] };

describe('the ways to sign in', () => {
  it('only shows what the server says is on', async () => {
    openApp('/login', { methods: { registrationOpen: false, passwordResetByMail: false } });
    await screen.findByRole('button', { name: 'Sign in' });
    const main = screen.getByRole('main');
    expect(main.querySelectorAll('a')).toHaveLength(0);
    expect(screen.queryByRole('radiogroup')).not.toBeInTheDocument();
  });

  it('shows all six', async () => {
    openApp('/login', { methods: everyMethod });
    expect(await screen.findByRole('radio', { name: 'LetsMeet account' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Company account' })).toBeInTheDocument();
    for (const [name, method] of [
      ['Sign in with Windows', 'windows'],
      ['Continue with Microsoft', 'microsoft'],
      ['Continue with Google', 'google'],
      ['Continue with Okta', 'okta'],
    ]) {
      expect(screen.getByRole('link', { name })).toHaveAttribute(
        'href',
        `/api/account/login/${method}?returnUrl=%2Factivities`,
      );
    }
  });

  it('has a form for a company account alone', async () => {
    openApp('/login', {
      methods: { local: false, directory: true, registrationOpen: false },
    });
    expect(await screen.findByLabelText('Company user name')).toBeInTheDocument();
    expect(screen.queryByText('Forgot your password?')).not.toBeInTheDocument();
  });

  it('sends a company account to the directory, and never a password that was typed for the other one', async () => {
    const { user, address } = openApp('/login', { methods: everyMethod });
    await user.type(await screen.findByLabelText('User name'), 'bob');
    await user.type(password(), 'my own password');
    await user.click(screen.getByRole('radio', { name: 'Company account' }));
    expect(password()).toHaveValue('');

    const local = vi.fn(() => HttpResponse.error());
    mockServer.use(http.post('*/api/account/login', local));
    await user.type(screen.getByLabelText('Company user name'), 'bob');
    await user.type(password(), 'the company password{Enter}');
    await waitFor(() => expect(address()).toBe('/activities'));
    expect(local).not.toHaveBeenCalled();
  });
});

describe('signing in', () => {
  it('leads to the page that was asked for', async () => {
    const { user, address } = openApp('/members/7?tab=photos');
    await user.type(await screen.findByLabelText('User name'), 'bob');
    await user.type(password(), 'a password{Enter}');
    await waitFor(() => expect(address()).toBe('/members/7?tab=photos'));
  });

  it.each(['/.//evil.example', 'https://evil.example', '/x/..//evil.example'])(
    'never leads to %s',
    async (returnUrl) => {
      const search = new URLSearchParams({ returnUrl });
      const { address } = openApp(`/login?${search}`, { user: 'bob' });
      await waitFor(() => expect(address()).toBe('/activities'));
    },
  );

  it('keeps what was typed when the password is wrong, and says so at the field and to a screen reader', async () => {
    const { user, address } = openApp('/login');
    await user.type(await screen.findByLabelText('User name'), 'bob');
    await user.type(password(), 'wrong');
    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    const text = 'The user name or the password is not right';
    expect(await screen.findByRole('alert')).toHaveTextContent(text);
    expect(password()).toHaveAccessibleDescription(text);
    expect(password()).toBeInvalid();
    expect(password()).toHaveFocus();
    expect(address()).toBe('/login');
    expect(screen.getByLabelText('User name')).toHaveValue('bob');
    expect(screen.getByRole('button', { name: 'Sign in' })).toBeEnabled();
  });

  it('shows the request number when the server fails', async () => {
    const { user } = openApp('/login', {
      broken: [{ path: '/api/account/login', how: 500 }],
    });
    await user.type(await screen.findByLabelText('User name'), 'bob');
    await user.type(password(), 'a password{Enter}');
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Request number: 0HNA7QK2M4T1C:0000002B',
    );
  });

  it('says when the browser keeps no cookie', async () => {
    const { user } = openApp('/login');
    mockServer.use(http.get('*/api/account/me', () => refuse(401, 'LoginRequired', 'No.')));
    await user.type(await screen.findByLabelText('User name'), 'bob');
    await user.type(password(), 'a password{Enter}');
    expect(await screen.findByRole('alert')).toHaveTextContent('Allow cookies');
  });
});

describe('a new installation', () => {
  const methods = { setupOpen: true, registrationOpen: false };

  async function fill(user: ReturnType<typeof openApp>['user'], userName: string) {
    await user.type(await screen.findByLabelText('User name'), userName);
    await user.type(screen.getByLabelText('Email (optional)'), 'nora@example.com');
    await user.type(password(), 'a long password');
    await user.type(
      screen.getByLabelText('Repeat the password', { selector: 'input' }),
      'a long password{Enter}',
    );
  }

  it('asks for the first administrator, and signs in with it', async () => {
    const { user } = openApp('/', { methods });
    expect(await screen.findByRole('heading', { name: 'Set up LetsMeet' })).toBeInTheDocument();
    await fill(user, 'nora');
    await user.click(await screen.findByRole('button', { name: /^Menu of nora/ }));
    expect(await screen.findByRole('menuitem', { name: 'Administration' })).toBeInTheDocument();
  });

  it('shows the form also to somebody who wants to register', async () => {
    const { address } = openApp('/register', { methods });
    expect(await screen.findByRole('heading', { name: 'Set up LetsMeet' })).toBeInTheDocument();
    expect(address()).toBe('/login');
  });

  it('needs no email address', async () => {
    const { user } = openApp('/', { methods });
    await user.type(await screen.findByLabelText('User name'), 'nora');
    await user.type(password(), 'a long password');
    await user.type(
      screen.getByLabelText('Repeat the password', { selector: 'input' }),
      'a long password{Enter}',
    );
    expect(await screen.findByRole('button', { name: /^Menu of nora/ })).toBeInTheDocument();
  });

  it('shows mistakes at their fields before anything is sent', async () => {
    const { user } = openApp('/', { methods });
    await user.type(await screen.findByLabelText('Email (optional)'), 'nora');
    await user.type(password(), 'short');
    await user.click(screen.getByRole('button', { name: 'Create administrator' }));
    expect(screen.getByLabelText('User name')).toHaveAccessibleDescription('Enter a user name.');
    expect(screen.getByLabelText('User name')).toHaveFocus();
    expect(screen.getByText('Use at least 10 characters.')).toBeInTheDocument();
    expect(screen.getByText('The passwords are not the same.')).toBeInTheDocument();
    expect(screen.getByText(/like ana@example\.com/)).toBeInTheDocument();
  });

  it('shows what the server refuses at its field', async () => {
    const { user } = openApp('/', { methods });
    await fill(user, 'taken');
    await waitFor(() =>
      expect(screen.getByLabelText('User name')).toHaveAccessibleDescription(
        'This user name is taken',
      ),
    );
    expect(screen.getByLabelText('User name')).toHaveFocus();
  });

  it('gives a clear answer when somebody else was first', async () => {
    const { user } = openApp('/', { methods });
    await screen.findByRole('heading', { name: 'Set up LetsMeet' });
    await fetch(new URL('/api/account/setup', location.origin), {
      method: 'POST',
      body: JSON.stringify({ userName: 'quick', email: 'quick@example.com', password: 'x' }),
    });
    mockServer.use(http.get('*/api/account/me', () => refuse(401, 'LoginRequired', 'No.')));
    await fill(user, 'nora');
    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
    expect(screen.getByText(/Somebody else has just created the administrator/)).toBeVisible();
  });
});

it('says what failed and loads again', async () => {
  const { user } = openApp('/login', { broken: [{ path: '/api/account/methods', how: 500 }] });
  expect(await screen.findByText('This could not be loaded')).toBeInTheDocument();
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Sign in');
  expect(screen.getByText(/Request number/)).toBeInTheDocument();
  mockServer.use(
    http.get('*/api/account/methods', () =>
      HttpResponse.json({ local: true, providers: [], setupOpen: false }),
    ),
  );
  await user.click(screen.getByRole('button', { name: 'Try again' }));
  expect(await screen.findByLabelText('User name')).toBeInTheDocument();
  expect(document.body).not.toHaveFocus();
});

it('is found at its first address too, with the place to return to', async () => {
  const { address } = openApp('/sign-in?returnUrl=%2Fmembers%2F1');
  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
  expect(address()).toBe('/login?returnUrl=%2Fmembers%2F1');
});
