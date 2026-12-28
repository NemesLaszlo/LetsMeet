import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { AppError } from '../../api/app-error';
import { endSession, forgetPreviousPerson } from './session';

/** The store of all server data, with the rules that hold for every request. */
export function createQueryClient(): QueryClient {
  const noticeEnd = (error: unknown) => {
    if (error instanceof AppError && error.kind === 'unauthorized') endSession(client);
  };
  const client: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError: noticeEnd }),
    mutationCache: new MutationCache({ onError: noticeEnd }),
    defaultOptions: {
      queries: {
        staleTime: 10_000,
        // A page without a connection says so, instead of waiting for one without a word.
        networkMode: 'always',
        refetchOnReconnect: true,
        retry: (count, error) =>
          count < 1 && error instanceof AppError && ['offline', 'server'].includes(error.kind),
      },
      mutations: { networkMode: 'always' },
    },
  });
  forgetPreviousPerson(client);
  return client;
}
