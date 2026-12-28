import { Button, Text, VisuallyHidden } from '@mantine/core';
import { type ReactNode, useRef } from 'react';
import { toAppError } from '../../api/app-error';
import { ErrorPanel } from './error-panel';
import { shownData } from './shown-data';
import classes from './states.module.css';

interface Props<T> {
  /** The result of `useQuery`, or what a list that loads in parts makes of its own. */
  query: {
    data: T | undefined;
    /** The generated client gives it the type of the answer, but what it throws is an `AppError`. */
    error: unknown;
    isError: boolean;
    isFetching: boolean;
    refetch: () => Promise<unknown>;
  };
  /** Skeletons in the shape of the content. */
  loading: ReactNode;
  /** The content. An empty list shows a `StatePanel` here. */
  children: (data: T) => ReactNode;
}

/**
 * Shows what a query loads in all its states: loading, failed with "Try again", offline, not found, and the content. When loading again
 * fails, the old content stays with a note above it, but something that is gone or forbidden now goes away.
 */
export function QueryView<T>({ query, loading, children }: Props<T>) {
  const place = useRef<HTMLDivElement>(null);
  const { isFetching } = query;
  const data = shownData(query);
  const error = query.isError ? toAppError(query.error) : null;

  function retry(): void {
    // The button goes away when the content arrives. The focus waits here, not at the top of the page.
    place.current?.focus({ preventScroll: true });
    if (!isFetching) void query.refetch();
  }

  function content(): ReactNode {
    if (error && data === undefined) {
      return <ErrorPanel error={error} retry={retry} retrying={isFetching} />;
    }
    if (data === undefined) {
      return (
        <div aria-busy>
          <VisuallyHidden role="status">Loading</VisuallyHidden>
          <div aria-hidden>{loading}</div>
        </div>
      );
    }
    return (
      <>
        {error && (
          <div className={classes.stale} role="status">
            <Text>This could not be loaded again. What you see may be out of date.</Text>
            <Button variant="subtle" onClick={retry} aria-disabled={isFetching}>
              Try again
            </Button>
          </div>
        )}
        {children(data)}
      </>
    );
  }

  return (
    <div ref={place} tabIndex={-1}>
      {content()}
    </div>
  );
}
