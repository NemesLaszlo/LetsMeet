import type { RouteObject } from 'react-router';

/** Not a page: this is shown inside the page of an activity, where its `<Outlet>` is. */
export const commentRoutes: RouteObject[] = [
  { index: true, lazy: () => import('./comments-section') },
];
