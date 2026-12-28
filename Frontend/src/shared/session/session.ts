import { type QueryClient, queryOptions } from '@tanstack/react-query';
import { AppError } from '../../api/app-error';
import { account, type User } from '../../api/account';
import type { Permission } from '../permissions/texts';

export interface Session {
  user: User | null;
  /** The person has left or is about to, so the next one does not have to land on the same page. */
  left?: boolean;
}

/** The first part of the key of data that does not belong to a person. It stays when somebody signs in or out. */
export const publicData = 'public';
const sessionKey = 'session';

export const sessionQuery = queryOptions({
  queryKey: [sessionKey],
  queryFn: async ({ signal, client }): Promise<Session> => {
    const user = await account.me(signal);
    return user ? { user } : { user, left: hasLeft(client) };
  },
  staleTime: 60_000,
});

function hasLeft(client: QueryClient): boolean {
  return client.getQueryData<Session>([sessionKey])?.left ?? false;
}

export const signInMethodsQuery = queryOptions({
  queryKey: [publicData, 'sign-in-methods'],
  queryFn: ({ signal }) => account.signInMethods(signal),
});

/** Never ask for `SuperAdmin` as well: the list of an administrator already has every permission in it. */
export function hasPermission({ permissions }: User, permission: Permission): boolean {
  return permissions.includes(permission);
}

/** Reads who is signed in now. Call it after the server has accepted a sign-in. */
export async function startSession(client: QueryClient): Promise<void> {
  const { user } = await client.fetchQuery({ ...sessionQuery, staleTime: 0 });
  if (!user) {
    throw new AppError('unexpected', {
      message:
        'Your browser did not keep the sign-in. Allow cookies for this site, then try again.',
    });
  }
  tellOtherTabs();
}

/**
 * Nobody is signed in anymore: after signing out or deleting the account (`left`), and after every answer that says so (401). The pages
 * for signed-in people notice it and lead to the sign-in page.
 */
export function endSession(client: QueryClient, { left = false } = {}): void {
  void client.cancelQueries({ queryKey: sessionQuery.queryKey });
  client.setQueryData(sessionQuery.queryKey, { user: null, left: left || hasLeft(client) });
  if (left) tellOtherTabs();
}

export async function signOut(client: QueryClient): Promise<void> {
  // Before the request: another one can get its 401 earlier than this one its answer, and it does not know that the person wanted to leave.
  setLeft(client, true);
  try {
    await account.signOut();
  } catch (error) {
    // The session had already ended.
    if (!(error instanceof AppError && error.kind === 'unauthorized')) {
      setLeft(client, false);
      throw error;
    }
  }
  endSession(client, { left: true });
}

function setLeft(client: QueryClient, left: boolean): void {
  client.setQueryData(sessionQuery.queryKey, (session) => session && { ...session, left });
}

/** Removes everything that was loaded for one person as soon as it is somebody else or nobody. */
export function forgetPreviousPerson(client: QueryClient): void {
  let previous: string | null | undefined;
  client.getQueryCache().subscribe((event) => {
    if (event.type !== 'updated' || event.query.queryKey[0] !== sessionKey) return;
    const session = event.query.state.data as Session | undefined;
    if (!session) return;
    const current = session.user?.id ?? null;
    if (previous && previous !== current) {
      client.removeQueries({
        predicate: ({ queryKey }) => queryKey[0] !== sessionKey && queryKey[0] !== publicData,
      });
      client.getMutationCache().clear();
    }
    previous = current;
  });
}

const channelName = 'letsmeet-session';
/** A tab also hears its own messages, and has to know them. */
const thisTab = Math.random();

function tellOtherTabs(): void {
  const channel = new BroadcastChannel(channelName);
  channel.postMessage(thisTab);
  channel.close();
}

/** Signing in or out in one tab counts in all of them. Returns a function that stops it. */
export function listenToOtherTabs(client: QueryClient): () => void {
  const channel = new BroadcastChannel(channelName);
  channel.onmessage = ({ data }) => {
    if (data !== thisTab) void client.invalidateQueries({ queryKey: sessionQuery.queryKey });
  };
  return () => channel.close();
}
