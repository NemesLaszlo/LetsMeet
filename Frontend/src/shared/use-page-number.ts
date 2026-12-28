import { useSearchParams } from 'react-router';

/** The number of the page in the address, from 1. */
export function usePageNumber(): number {
  const [search] = useSearchParams();
  const page = Number(search.get('page') ?? 1);
  return Number.isSafeInteger(page) && page > 0 ? page : 1;
}
