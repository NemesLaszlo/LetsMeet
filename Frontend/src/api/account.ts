import { AppError } from './app-error';
import { client } from './generated/client.gen';

/*
 * The calls of the account library, written by hand because its endpoints are not in the contract yet. This is the only file of that kind.
 * When they are in `openapi.json`, it goes away and its callers use the generated client. Nothing has checked it against a server so far.
 */

/** `GET /api/account/me` */
export interface User {
  id: string;
  userName: string;
  displayName: string;
  email: string | null;
  emailConfirmed: boolean;
  /** All that the person may do. What a permission includes is in the list too, and everybody has `Public`. */
  permissions: string[];
}

/** An entry of `GET /api/account/permissions`: a permission of the server, with everything that it includes. */
export interface OfferedPermission {
  name: string;
  includes: string[];
}

/** `GET /api/account/methods`: what the sign-in page can offer. */
export interface SignInMethods {
  local: boolean;
  directory: boolean;
  windows: boolean;
  /** The part of the address that starts the sign-in: `microsoft`, `google`, `okta`. */
  providers: string[];
  registrationOpen: boolean;
  passwordResetByMail: boolean;
  /** True until the first administrator exists. */
  setupOpen: boolean;
}

export interface Credentials {
  userName: string;
  password: string;
}

export interface FirstAdministrator extends Credentials {
  /** Only for a forgotten password, so it may be missing. */
  email: string | null;
}

/** The refusals of these calls that a page tells apart. */
export type AccountErrorCode = 'WrongPassword' | 'UserNameTaken';

async function read<T>(url: string, signal: AbortSignal): Promise<T> {
  return (await client.get<{ 200: T }, unknown, true>({ url, signal })).data as T;
}

const send = (url: string, body?: unknown) => client.post({ url, body });

export const account = {
  signInMethods: (signal: AbortSignal) => read<SignInMethods>('/api/account/methods', signal),

  /** The signed-in user, or null. */
  async me(signal: AbortSignal): Promise<User | null> {
    try {
      return await read<User>('/api/account/me', signal);
    } catch (error) {
      if (error instanceof AppError && error.kind === 'unauthorized') return null;
      throw error;
    }
  },

  signIn: (credentials: Credentials) => send('/api/account/login', credentials),
  signInWithDirectory: (credentials: Credentials) =>
    send('/api/account/login/directory', credentials),

  /** Creates the first administrator and signs in with it. */
  setUp: (administrator: FirstAdministrator) => send('/api/account/setup', administrator),

  signOut: () => send('/api/account/logout'),
};

/**
 * Where the browser goes to sign in with Windows or a provider. It leaves the application and comes back to `returnUrl`, which has
 * to come from `safePath`.
 */
export function signInAddress(method: string, returnUrl: string): string {
  return `/api/account/login/${encodeURIComponent(method)}?returnUrl=${encodeURIComponent(returnUrl)}`;
}
