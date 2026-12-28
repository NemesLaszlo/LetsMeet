import { useMediaQuery } from '@mantine/hooks';

/** From a tablet that is turned to the side, like `$md` in CSS. Prefer CSS; this is for what is built in another way below that. */
export function useIsWide(): boolean {
  return useMediaQuery('(min-width: 62em)', true, { getInitialValueInEffect: false });
}
