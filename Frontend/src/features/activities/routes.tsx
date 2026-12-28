import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

/** The page of an activity shows the comments, which are a feature of their own. So the frame hands them in. */
export const activityRoutes = (comments: RouteObject[]): RouteObject[] => [
  { path: paths.activities, lazy: () => import('./activities-page') },
  { path: paths.newActivity, lazy: () => import('./new-activity-page') },
  { path: paths.activity(':id'), lazy: () => import('./activity-page'), children: comments },
  { path: paths.editActivity(':id'), lazy: () => import('./edit-activity-page') },
];
