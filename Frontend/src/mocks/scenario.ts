import type { SignInMethods } from '../api/account';
import type { AppInfoDto } from '../api/generated';
import type { Permission } from '../shared/permissions/texts';

/** What the stand-in for the server should do. Every test starts one of its own. */
export interface Scenario {
  /** The user name of who is signed in: `bob` has no special permission, `ida` reads the audit, `sam` moderates, `ava` is an administrator. */
  user?: string;
  /** This person was given this permission instead of the one in `people.ts`. */
  holds?: Permission;
  methods?: Partial<SignInMethods>;
  app?: Partial<Omit<AppInfoDto, 'links'>> & { links?: Partial<AppInfoDto['links']> };
  /** Requests whose path starts with `path` fail with this status, find no server, or never get an answer. */
  broken?: { path: string; how: number | 'offline' | 'hang' }[];
}
