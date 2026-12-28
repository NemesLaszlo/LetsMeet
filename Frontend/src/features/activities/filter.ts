import { useSearchParams } from 'react-router';
import type { ActivityFilter } from '../../api/generated';

export const filterNames: Record<ActivityFilter, string> = {
  All: 'All',
  Going: 'Going',
  Hosting: 'Hosting',
};

interface Filter {
  show: ActivityFilter;
  /** The first day, as `2027-01-14`. Null: from now on. */
  from: string | null;
}

/** What the list shows. It lives in the address: `?show=Going&from=2027-01-14`. What makes no sense there counts as not given. */
export function useFilter(): [Filter, (change: Partial<Filter>) => void] {
  const [search, setSearch] = useSearchParams();
  const show = search.get('show') ?? '';
  const from = search.get('from');
  const filter: Filter = {
    show: Object.hasOwn(filterNames, show) ? (show as ActivityFilter) : 'All',
    from: from && isDay(from) ? from : null,
  };

  function change(part: Partial<Filter>): void {
    const next = { ...filter, ...part };
    setSearch({
      ...(next.show !== 'All' && { show: next.show }),
      ...(next.from && { from: next.from }),
    });
  }

  return [filter, change];
}

/** February 30 has the right form, but the calendar cannot show it. */
function isDay(text: string): boolean {
  const day = new Date(`${text}T00:00Z`);
  return !Number.isNaN(+day) && day.toISOString().slice(0, 10) === text;
}
