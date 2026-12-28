import type { RouteObject } from 'react-router';

/** Not a page: this is shown inside the page of a member, where its `<Outlet>` is. */
export const photoRoutes: RouteObject[] = [{ index: true, lazy: () => import('./photos-section') }];
