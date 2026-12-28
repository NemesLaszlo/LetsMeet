import type { QueryClient } from '@tanstack/react-query';
import { reload } from '../../api/reload';

/** After a change of the photos. The main one is next to the name everywhere. */
export function reloadPhotos(client: QueryClient): Promise<void> {
  return reload(
    client,
    'membersGet',
    'membersGetOwn',
    'activitiesGet',
    'activitiesList',
    'activitiesListAttendees',
    'memberActivitiesList',
    'followsListFollowers',
    'followsListFollowing',
  );
}
