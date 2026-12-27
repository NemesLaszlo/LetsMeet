import {
  type Icon,
  IconActivity,
  IconAdjustments,
  IconBug,
  IconCalendarEvent,
  IconFileText,
  IconFlag,
  IconHistory,
  IconSettings,
  IconUserCircle,
  IconUserCog,
  IconUsers,
} from '@tabler/icons-react';
import type { Role } from '../api/server';
import { paths } from '../shared/paths';

export interface Place {
  label: string;
  path: string;
  icon: Icon;
  /** Only people with this role see it. */
  role?: Role;
  /** Shows how many reports wait. */
  counts?: 'openReports';
}

const activities: Place = { label: 'Activities', path: paths.activities, icon: IconCalendarEvent };
const moderation: Place = {
  label: 'Moderation',
  path: paths.moderation,
  icon: IconFlag,
  role: 'Moderator',
  counts: 'openReports',
};

/** In the header, from a tablet up. On a phone these are in the menu too. */
export const headerPlaces: Place[] = [activities, moderation];

/** In the menu of the own picture. */
export const menuPlaces = (userId: string): Place[] => [
  { label: 'My page', path: paths.member(userId), icon: IconUserCircle },
  { label: 'Account', path: paths.account, icon: IconUserCog },
  moderation,
  { label: 'Administration', path: paths.administration, icon: IconSettings, role: 'Admin' },
];

/** The pages of the administration, which have a navigation of their own. */
export const adminPlaces: Place[] = [
  { label: 'Users', path: paths.users, icon: IconUsers },
  { label: 'Audit', path: paths.audit, icon: IconHistory },
  { label: 'API errors', path: paths.apiErrors, icon: IconBug },
  { label: 'Log files', path: paths.logFiles, icon: IconFileText },
  { label: 'Status', path: paths.status, icon: IconActivity },
  { label: 'Settings', path: paths.settings, icon: IconAdjustments },
];
