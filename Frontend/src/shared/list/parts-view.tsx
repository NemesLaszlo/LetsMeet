import { Button, VisuallyHidden } from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import { type ReactNode, useEffect, useRef } from 'react';
import { toAppError } from '../../api/app-error';
import { ErrorText } from '../states/error-text';
import { QueryView } from '../states/query-view';
import type { PartsQuery } from './parts';
import classes from './parts-view.module.css';

interface Props<Item, Part extends { items: Item[] }> {
  query: PartsQuery<Part>;
  loading: ReactNode;
  empty: ReactNode;
  /** The button for the next part, such as "More activities". */
  more: string;
  /** Loads the next part as soon as the end of the list is near. Without it, only the button does. */
  endless?: boolean;
  children: (items: Item[], parts: Part[]) => ReactNode;
}

/** A list that loads in parts, in all its states. When the next part fails, the ones before it stay. */
export function PartsView<Item, Part extends { items: Item[] }>(props: Props<Item, Part>) {
  const { query, loading, empty, children } = props;
  const { data, error, isError, isFetching, isFetchNextPageError, refetch } = query;
  return (
    <QueryView
      // A next part that fails has its own message at the end of the list.
      query={{ data, error, isError: isError && !isFetchNextPageError, isFetching, refetch }}
      loading={loading}
    >
      {({ pages }) => {
        const items = pages.flatMap((part) => part.items);
        if (items.length === 0) return empty;
        return (
          <>
            {children(items, pages)}
            <NextPart {...props} />
          </>
        );
      }}
    </QueryView>
  );
}

function NextPart<Item, Part extends { items: Item[] }>({
  query,
  more,
  endless,
}: Pick<Props<Item, Part>, 'query' | 'more' | 'endless'>) {
  const place = useRef<HTMLDivElement>(null);
  const { ref, entry } = useIntersection({ rootMargin: '300px' });
  const { hasNextPage, isFetching, isFetchNextPageError, isFetchingNextPage, fetchNextPage } =
    query;
  const isNear = endless && entry?.isIntersecting;

  useEffect(() => {
    // After a failure the person decides, or a server that is away would be asked again and again.
    if (isNear && hasNextPage && !isFetching && !isFetchNextPageError) void fetchNextPage();
  }, [isNear, hasNextPage, isFetching, isFetchNextPageError, fetchNextPage]);

  function load(): void {
    // The button goes away after the last part. The focus stays at the end of the list.
    place.current?.focus({ preventScroll: true });
    if (!isFetching) void fetchNextPage();
  }

  return (
    <div ref={place} tabIndex={-1} className={classes.next}>
      <VisuallyHidden role="status">{isFetchingNextPage && 'Loading more'}</VisuallyHidden>
      {isFetchNextPageError && (
        <div role="alert">
          <ErrorText error={toAppError(query.error)} />
        </div>
      )}
      {hasNextPage && (
        <Button ref={ref} variant="default" onClick={load} aria-disabled={isFetching}>
          {isFetchNextPageError ? 'Try again' : more}
        </Button>
      )}
    </div>
  );
}
