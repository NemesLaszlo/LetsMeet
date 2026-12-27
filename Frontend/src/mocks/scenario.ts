import type { AppInfo, SignInMethods } from '../api/server';

/** What the stand-in for the server should do. Every test starts one of its own. */
export interface Scenario {
  /** The user name of who is signed in: `bob` is a member, `sam` a moderator, `ava` an administrator. */
  user?: string;
  methods?: Partial<SignInMethods>;
  app?: Partial<AppInfo>;
  /** Requests whose path starts with `path` fail with this status, find no server, or never get an answer. */
  broken?: { path: string; how: number | 'offline' | 'hang' }[];
}
