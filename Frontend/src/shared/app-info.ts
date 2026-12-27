import { queryOptions, useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { type AppInfo, server } from '../api/server';
import { defaultName } from './brand';
import { publicData } from './session/session';

const appInfoQuery = queryOptions({
  queryKey: [publicData, 'app-info'],
  queryFn: ({ signal }) => server.appInfo(signal),
  staleTime: 5 * 60_000,
});

const fallback: AppInfo = { name: defaultName, logo: null, links: {}, version: '', demo: false };

/** Name, logo, links and version. Never waits: until the server has answered, it is LetsMeet with its own logo. */
export function useAppInfo(): AppInfo {
  return useQuery(appInfoQuery).data ?? fallback;
}

export function useDocumentTitle(title: string): void {
  const { name } = useAppInfo();
  useEffect(() => {
    document.title = `${title} · ${name}`;
  }, [title, name]);
}
