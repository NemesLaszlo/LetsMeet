import { useMediaQuery } from '@mantine/hooks';

/** Below a tablet, like `$below-sm` in CSS. Prefer CSS; this is for components that are built in another way on a phone. */
export function useIsPhone(): boolean {
  return useMediaQuery('(max-width: 47.99em)', false, { getInitialValueInEffect: false });
}
