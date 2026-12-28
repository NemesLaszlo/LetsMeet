import {
  type InfiniteData,
  type QueryFunction,
  type QueryKey,
  type SkipToken,
  useInfiniteQuery,
  type UseInfiniteQueryResult,
} from '@tanstack/react-query';

/** A list that loads in parts, which all have `items`. */
export type PartsQuery<Part> = UseInfiniteQueryResult<InfiniteData<Part>, unknown>;

/** Where the next part begins. */
interface Paging<Part> {
  initialPageParam: unknown;
  getNextPageParam: (part: Part) => unknown;
}

/**
 * Loads a list in parts: `useParts(activitiesListInfiniteOptions({ … }), byCursor)`. The type of the parts comes from the generated options,
 * which `useInfiniteQuery` alone does not find in them.
 */
export function useParts<Part, Key extends QueryKey, Param>(
  { queryKey, queryFn }: { queryKey: Key; queryFn?: QueryFunction<Part, Key, Param> | SkipToken },
  { initialPageParam, getNextPageParam }: Paging<Part>,
): PartsQuery<Part> {
  return useInfiniteQuery<Part, unknown, InfiniteData<Part>, Key, Param>({
    queryKey,
    queryFn,
    initialPageParam: initialPageParam as Param,
    getNextPageParam: (part) => getNextPageParam(part) as Param | undefined,
  });
}

/** For lists of the server that have a cursor. */
export const byCursor = {
  // The first part has no cursor.
  initialPageParam: {},
  getNextPageParam: ({ nextCursor }: { nextCursor: string | null }) => nextCursor ?? undefined,
};

/** For lists of the server that count their items. */
export const byOffset = {
  initialPageParam: 0,
  getNextPageParam: (part: { offset: number; totalItemCount: number; items: unknown[] }) => {
    const next = part.offset + part.items.length;
    // An empty part means that the list has become shorter in the meantime.
    return part.items.length > 0 && next < part.totalItemCount ? next : undefined;
  },
};
