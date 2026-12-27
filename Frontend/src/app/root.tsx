import { Center, Loader } from '@mantine/core';
import { useEffect, useRef } from 'react';
import { Outlet, ScrollRestoration, useLocation } from 'react-router';
import { useVisibleField } from '../shared/use-visible-field';

/** What every page has, signed in or not. */
export function Root() {
  usePageFocus();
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

/** After going to another page the focus is on its heading, so a screen reader reads it and Tab goes on from there. */
function usePageFocus(): void {
  const { pathname } = useLocation();
  const previous = useRef(pathname);
  useEffect(() => {
    if (previous.current === pathname) return;
    previous.current = pathname;
    document.querySelector<HTMLElement>('main h1')?.focus({ preventScroll: true });
  }, [pathname]);
}
