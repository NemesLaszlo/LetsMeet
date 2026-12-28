import { queryOptions, useQuery } from '@tanstack/react-query';
import { server } from '../api/server';
import { hasPermission } from './session/session';
import { useUser } from './session/user-context';

/** How many reports wait for a moderator. Invalidate it after closing one: `invalidateQueries(openReportsQuery)`. */
export const openReportsQuery = queryOptions({
  queryKey: ['moderation', 'summary'],
  queryFn: ({ signal }) => server.openReports(signal),
  refetchInterval: 60_000,
});

/** 0 for people who are not moderators, without asking the server. */
export function useOpenReports(): number {
  const isModerator = hasPermission(useUser(), 'Moderator');
  const { data = 0 } = useQuery({ ...openReportsQuery, enabled: isModerator });
  return isModerator ? data : 0;
}
