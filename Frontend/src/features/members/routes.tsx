import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

/** The page of a member shows the photos, which are a feature of their own. So the frame hands them in. */
export const memberRoutes = (photos: RouteObject[]): RouteObject[] => [
  { path: paths.member(':id'), lazy: () => import('./member-page'), children: photos },
];
