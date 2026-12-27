import type { RouteObject } from 'react-router';
import { paths } from '../../../shared/paths';

export const userRoutes: RouteObject[] = [
  { path: paths.users, lazy: () => import('./users-page') },
];
