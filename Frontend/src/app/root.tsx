import { Center, Loader } from '@mantine/core';
import { modals } from '@mantine/modals';
import { useEffect, useRef } from 'react';
import { Outlet, ScrollRestoration, useLocation } from 'react-router';
import { useVisibleField } from '../shared/use-visible-field';

/** What every page has, signed in or not. */
export function Root() {
  usePageChange();
  useVisibleField();
  return (
    <>
      <Outlet />
      <ScrollRestoration />
    </>
  );
}

/** Before the first page is there. */
export function AppLoading() {
  return (
    <Center component="main" mih="60vh">
      <Loader role="status" aria-label="Loading" />
    </Center>
  );
}

/**
 * After going to another page the focus is on its heading, so a screen reader reads it and Tab goes on from there. A question of the page
 * before, such as "Delete this photo?", goes away with it and counts as answered with no.
 */
function usePageChange(): void {
  const { pathname } = useLocation();
  const previous = useRef(pathname);
  useEffect(() => {
    if (previous.current === pathname) return;
    previous.current = pathname;
    modals.closeAll();
    document.querySelector<HTMLElement>('main h1')?.focus({ preventScroll: true });
  }, [pathname]);
}
