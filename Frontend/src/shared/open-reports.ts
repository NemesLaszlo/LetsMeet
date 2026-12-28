import { useQuery } from '@tanstack/react-query';
import { moderationGetSummaryOptions } from '../api/generated/@tanstack/react-query.gen';
import { hasPermission } from './session/session';
import { useUser } from './session/user-context';

/** How many reports wait for a moderator. After closing one: `reload(client, 'moderationGetSummary')`. */
export const openReportsQuery = { ...moderationGetSummaryOptions(), refetchInterval: 60_000 };

/** 0 for people who are not moderators, without asking the server. */
export function useOpenReports(): number {
  const isModerator = hasPermission(useUser(), 'Moderator');
  const { data } = useQuery({ ...openReportsQuery, enabled: isModerator });
  return (isModerator && data?.openReports) || 0;
}
