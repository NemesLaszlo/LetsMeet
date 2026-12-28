import { AppError } from './app-error';
import { request } from './request';

/*
 * The place where the generated client comes in. Until `Backend/LetsMeet/openapi.json` exists, the few calls that the frame of the
 * application needs are written here by hand, after the plan and the account library. With the client this file goes away, and its
 * callers use `src/api/generated/`. A feature writes no calls of its own before that.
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

/** `GET /api/app`, as far as the frame needs it. */
export interface AppInfo {
  name: string;
  /** The address of a logo that an administrator has set, or null for the one of LetsMeet. */
  logo: string | null;
  /** The addresses that an administrator has set. */
  links: { privacy?: string | null; terms?: string | null; contact?: string | null };
  version: string;
  demo: boolean;
}

export interface Credentials {
  userName: string;
  password: string;
}

export interface FirstAdministrator extends Credentials {
  /** Only for a forgotten password, so it may be missing. */
  email: string | null;
}

export const server = {
  appInfo: (signal: AbortSignal) => request<AppInfo>('/api/app', { signal }),

  signInMethods: (signal: AbortSignal) =>
    request<SignInMethods>('/api/account/methods', { signal }),

  /** The signed-in user, or null. */
  async me(signal: AbortSignal): Promise<User | null> {
    try {
      return await request<User>('/api/account/me', { signal });
    } catch (error) {
      if (error instanceof AppError && error.kind === 'unauthorized') return null;
      throw error;
    }
  },

  signIn: (credentials: Credentials) =>
    request<unknown>('/api/account/login', { method: 'POST', body: credentials }),

  signInWithDirectory: (credentials: Credentials) =>
    request<unknown>('/api/account/login/directory', { method: 'POST', body: credentials }),

  /** Creates the first administrator and signs in with it. */
  setUp: (administrator: FirstAdministrator) =>
    request<unknown>('/api/account/setup', { method: 'POST', body: administrator }),

  signOut: () => request<unknown>('/api/account/logout', { method: 'POST' }),

  /** The picture of a member is part of the member's card. */
  ownPhotoId: async (signal: AbortSignal) =>
    (await request<{ mainPhotoId: string | null }>('/api/members/me', { signal })).mainPhotoId,

  openReports: async (signal: AbortSignal) =>
    (await request<{ openReports: number }>('/api/moderation/summary', { signal })).openReports,
};

/**
 * Where the browser goes to sign in with Windows or a provider. It leaves the application and comes back to `returnUrl`, which has
 * to come from `safePath`.
 */
export function signInAddress(method: string, returnUrl: string): string {
  return `/api/account/login/${encodeURIComponent(method)}?returnUrl=${encodeURIComponent(returnUrl)}`;
}

export function photoAddress(photoId: string, size: 'thumb' | 'full'): string {
  return `/api/photos/${encodeURIComponent(photoId)}/${size}`;
}
