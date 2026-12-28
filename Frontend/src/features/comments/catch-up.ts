import type { QueryClient } from '@tanstack/react-query';
import { toAppError } from '../../api/app-error';
import { commentsListChanges } from '../../api/generated';
import { reload } from '../../api/reload';
import { endSession } from '../../shared/session/session';
import { type Comments, withChanges } from './merge';

/** The place of the comments of an activity in the store. */
export const commentsKey = (activityId: string) => ['comments', activityId];

/**
 * Makes a function that asks for everything that has changed since the last known number. Call it as often as something could be missing: it
 * asks once at a time, and once more when somebody called it meanwhile.
 */
export function createCatchUp(client: QueryClient, activityId: string): () => Promise<void> {
  const queryKey = commentsKey(activityId);
  let isRunning = false;
  let isWanted = false;

  async function ask(): Promise<void> {
    do {
      isWanted = false;
      const known = client.getQueryData<Comments>(queryKey);
      // The first part is still on its way. Whoever loads it calls this afterwards.
      if (!known) return;
      const { data } = await commentsListChanges({
        path: { id: activityId },
        query: { after: known.last },
      });
      client.setQueryData<Comments>(queryKey, (now) => now && withChanges(now, data));
      isWanted ||= data.more;
    } while (isWanted);
  }

  return async () => {
    isWanted = true;
    if (isRunning) return;
    isRunning = true;
    try {
      await ask();
    } catch (thrown) {
      const { kind } = toAppError(thrown);
      if (kind === 'unauthorized') endSession(client);
      // The page of the activity finds out that it is gone, and says so.
      if (kind === 'notFound') await reload(client, 'activitiesGet');
      // Nothing to say about anything else: the page asks again in a few seconds.
    } finally {
      isRunning = false;
    }
  };
}
