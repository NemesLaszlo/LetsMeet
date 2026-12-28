import { useQueryClient } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { toAppError } from '../api/app-error';
import { endSession } from './session/session';
import { toasts } from './toasts';

/**
 * Runs something after a click, for example "Join" or "Sign out". While it runs, more clicks do nothing, so two quick ones cannot race.
 * An error is shown as a message. Give each item of a list its own component with its own `useAction`.
 */
export function useAction<Args extends unknown[]>(action: (...args: Args) => Promise<unknown>) {
  const client = useQueryClient();
  const running = useRef(false);
  const [busy, setBusy] = useState(false);

  async function run(...args: Args): Promise<void> {
    if (running.current) return;
    running.current = true;
    setBusy(true);
    try {
      await action(...args);
    } catch (thrown) {
      const error = toAppError(thrown);
      if (error.kind === 'unauthorized') endSession(client);
      else toasts.failed(error);
    } finally {
      running.current = false;
      setBusy(false);
    }
  }

  return { run, busy };
}
