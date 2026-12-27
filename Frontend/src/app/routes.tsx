import { Navigate, Outlet, type RouteObject } from 'react-router';
import { accountRoutes } from '../features/account/routes';
import { ownAccountRoutes } from '../features/account/own/routes';
import { activityRoutes } from '../features/activities/routes';
import { adminRoutes } from '../features/admin/routes';
import { userRoutes } from '../features/admin/users/routes';
import { memberRoutes } from '../features/members/routes';
import { moderationRoutes } from '../features/moderation/routes';
import { startPage } from '../shared/brand';
import { paths } from '../shared/paths';
import { AccountLayout } from './account-layout';
import { AdminLayout } from './admin-layout';
import { NotFoundPage, PageError } from './error-pages';
import { RequireRole, RequireSignedIn } from './guards';
import { AppLoading, Root } from './root';
import { Shell } from './shell';

/** An error in a page shows inside the frame, so that the navigation stays. */
const inFrame = (children: RouteObject[]): RouteObject[] => [
  { element: <Outlet />, errorElement: <PageError />, children },
];

/** Puts the routes of the features together. Who may open a page is decided here, and again by the server for its data. */
export const routes: RouteObject[] = [
  {
    element: <Root />,
    errorElement: <PageError />,
    HydrateFallback: AppLoading,
    children: [
      { element: <AccountLayout />, children: inFrame(accountRoutes) },
      {
        element: <RequireSignedIn />,
        children: [
          {
            element: <Shell />,
            children: inFrame([
              { path: '/', element: <Navigate replace to={startPage} /> },
              ...activityRoutes,
              ...memberRoutes,
              ...ownAccountRoutes,
              { element: <RequireRole role="Moderator" />, children: moderationRoutes },
              {
                element: <RequireRole role="Admin" />,
                children: [
                  { path: paths.administration, element: <Navigate replace to={paths.users} /> },
                  { element: <AdminLayout />, children: inFrame([...userRoutes, ...adminRoutes]) },
                ],
              },
              { path: '*', element: <NotFoundPage /> },
            ]),
          },
        ],
      },
    ],
  },
];
