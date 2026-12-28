import { Button, Group, Text } from '@mantine/core';
import { useEffect } from 'react';
import { useSearchParams } from 'react-router';
import { usePageNumber } from './use-page-number';

interface Props {
  total: number;
  pageSize: number;
}

/**
 * Moves through a list that comes in pages. The number is in the address, so a reload and the back button work. A page past the end, for
 * example after the last item of it was deleted, leads to the last one. It is hidden when everything fits on one page.
 */
export function Pager({ total, pageSize }: Props) {
  const [, setSearch] = useSearchParams();
  const page = usePageNumber();
  const last = Math.max(1, Math.ceil(total / pageSize));
  const isPastEnd = page > last;

  useEffect(() => {
    if (isPastEnd) setSearch((search) => withPage(search, last), { replace: true });
  }, [isPastEnd, last, setSearch]);

  if (last === 1) return null;

  const button = (label: string, target: number) => {
    const isPossible = target >= 1 && target <= last;
    return (
      <Button
        variant="default"
        // Not `disabled`, which would throw away the focus at the last page.
        aria-disabled={!isPossible}
        onClick={() => {
          if (isPossible) setSearch((search) => withPage(search, target));
        }}
      >
        {label}
      </Button>
    );
  };

  return (
    <Group component="nav" aria-label="Pages" justify="space-between" mt="md">
      {button('Previous', page - 1)}
      <Text role="status">
        Page {page} of {last}
      </Text>
      {button('Next', page + 1)}
    </Group>
  );
}

function withPage(search: URLSearchParams, page: number): URLSearchParams {
  const next = new URLSearchParams(search);
  if (page === 1) next.delete('page');
  else next.set('page', String(page));
  return next;
}
