import { queryOptions, useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { appGetInfo, type AppInfoDto } from '../api/generated';
import { defaultName } from './brand';
import { publicData } from './session/session';

const appInfoQuery = queryOptions({
  queryKey: [publicData, 'app-info'],
  queryFn: async ({ signal }) => (await appGetInfo({ signal })).data,
  staleTime: 5 * 60_000,
});

const fallback: AppInfoDto = {
  name: defaultName,
  logo: null,
  links: { privacy: null, terms: null, contact: null },
  version: '',
  demo: false,
  mail: false,
  comments: { transports: [] },
  // Not known yet, so the server says what is too much.
  photos: { maxUploadBytes: Infinity, maxPhotos: Infinity },
};

/** Name, logo, links, version, and what the server allows. Never waits: until the server has answered, it is LetsMeet with its own logo. */
export function useAppInfo(): AppInfoDto {
  return useQuery(appInfoQuery).data ?? fallback;
}

export function useDocumentTitle(title: string): void {
  const { name } = useAppInfo();
  useEffect(() => {
    document.title = `${title} · ${name}`;
  }, [title, name]);
}
