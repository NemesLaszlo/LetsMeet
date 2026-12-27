import { checkPages } from './support';

checkPages([
  { name: 'activities', path: '/activities', heading: 'Activities', scenario: { user: 'bob' } },
  {
    name: 'new-activity',
    path: '/activities/new',
    heading: 'New activity',
    scenario: { user: 'bob' },
  },
  { name: 'activity', path: '/activities/1', heading: 'Activity', scenario: { user: 'bob' } },
  {
    name: 'edit-activity',
    path: '/activities/1/edit',
    heading: 'Edit activity',
    scenario: { user: 'bob' },
  },
]);
