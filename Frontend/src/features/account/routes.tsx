import { redirect, type RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

export const accountRoutes: RouteObject[] = [
  { path: paths.signIn, lazy: () => import('./sign-in-page') },
  {
    // The first address of this page. Bookmarks still lead to it, with the place to return to.
    path: '/sign-in',
    loader: ({ request }) => redirect(paths.signIn + new URL(request.url).search),
  },
  { path: paths.register, lazy: () => import('./register-page') },
  { path: paths.confirmEmail, lazy: () => import('./confirm-email-page') },
  { path: paths.forgotPassword, lazy: () => import('./forgot-password-page') },
  { path: paths.resetPassword, lazy: () => import('./reset-password-page') },
];
