import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { type CommentDto, commentsList } from '../../api/generated';
import { useAppInfo } from '../../shared/app-info';
import { useAction } from '../../shared/use-action';
import { commentsKey, createCatchUp } from './catch-up';
import { listen } from './connection';
import {
  type Comments,
  fromFirstPart,
  hasGap,
  withComment,
  withOlder,
  withoutComment,
} from './merge';

/** A message can get lost while the connection stays, for example between two servers. */
const pauseWhenLive = 30_000;
const pauseOtherwise = 5_000;

/** The comments of an activity, which stay up to date while the page is open. */
export function useComments(activityId: string) {
  const client = useQueryClient();
  const { transports } = useAppInfo().comments;
  /** Null until the first try is over. */
  const [isLive, setIsLive] = useState<boolean | null>(null);
  const query = useQuery({
    queryKey: commentsKey(activityId),
    queryFn: async ({ signal }) =>
      fromFirstPart((await commentsList({ path: { id: activityId }, signal })).data),
    // Loading it again would throw away the older parts. The changes keep it up to date.
    staleTime: Infinity,
  });
  const catchUp = useMemo(() => createCatchUp(client, activityId), [client, activityId]);

  const change = useCallback(
    (how: (known: Comments) => Comments, sequence?: number) => {
      const known = client.getQueryData<Comments>(commentsKey(activityId));
      if (!known) return;
      client.setQueryData(commentsKey(activityId), how(known));
      if (sequence !== undefined && hasGap(known, sequence)) void catchUp();
    },
    [client, activityId, catchUp],
  );
  const add = useCallback(
    (comment: CommentDto) => change((known) => withComment(known, comment), comment.sequence),
    [change],
  );

  useEffect(
    () =>
      listen(activityId, transports, {
        onAdded: add,
        onRemoved: (removed) => change((known) => withoutComment(known, removed), removed.sequence),
        onChange: (isLive) => {
          setIsLive(isLive);
          void catchUp();
        },
      }),
    [activityId, transports, add, change, catchUp],
  );
  const { isSuccess } = query;
  useEffect(() => {
    // The connection can be there before the list, and the list can be from an earlier visit.
    if (isSuccess) void catchUp();
  }, [isSuccess, catchUp]);
  useEffect(() => {
    const timer = setInterval(() => void catchUp(), isLive ? pauseWhenLive : pauseOtherwise);
    return () => clearInterval(timer);
  }, [isLive, catchUp]);

  const older = useAction(async () => {
    const before = query.data?.items[0]?.sequence;
    const { data } = await commentsList({ path: { id: activityId }, query: { before } });
    change((known) => withOlder(known, data));
  });

  return {
    query,
    /** The connection was lost, or there never was one. */
    isReconnecting: isLive === false,
    add,
    remove: (commentId: string) => change((known) => withoutComment(known, { commentId })),
    older,
  };
}
