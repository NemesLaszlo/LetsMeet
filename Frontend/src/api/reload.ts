import type { QueryClient } from '@tanstack/react-query';
import type * as operations from './generated/sdk.gen';

type Operation = keyof typeof operations;

/**
 * After a change: loads again what these operations have answered, whatever their parameters were. What no page shows at the moment loads when
 * it is needed.
 */
export function reload(client: QueryClient, ...changed: Operation[]): Promise<void> {
  const names: string[] = changed;
  return client.invalidateQueries({
    predicate: ({ queryKey: [first] }) =>
      typeof first === 'object' && names.includes((first as { _id?: string })._id ?? ''),
  });
}
