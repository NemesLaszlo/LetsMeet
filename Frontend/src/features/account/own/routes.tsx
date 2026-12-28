import type { RouteObject } from 'react-router';
import { paths } from '../../../shared/paths';

export const ownAccountRoutes: RouteObject[] = [
  { path: paths.account, lazy: () => import('./own-account-page') },
];
