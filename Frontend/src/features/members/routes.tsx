import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

export const memberRoutes: RouteObject[] = [
  { path: paths.member(':id'), lazy: () => import('./member-page') },
];
