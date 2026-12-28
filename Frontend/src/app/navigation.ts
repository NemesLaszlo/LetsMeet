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
import type { User } from '../api/account';
import { paths } from '../shared/paths';
import type { Permission } from '../shared/permissions/texts';
import { hasPermission } from '../shared/session/session';

export interface Place {
  label: string;
  path: string;
  icon: Icon;
  /** Only people with this permission see the place and can open its page. */
  permission?: Permission;
  /** Shows how many reports wait. */
  counts?: 'openReports';
}

const activities: Place = { label: 'Activities', path: paths.activities, icon: IconCalendarEvent };
const moderation: Place = {
  label: 'Moderation',
  path: paths.moderation,
  icon: IconFlag,
  permission: 'Moderator',
  counts: 'openReports',
};

const administration: Place = {
  label: 'Administration',
  path: paths.administration,
  icon: IconSettings,
};
const pagesOfAdministration: Place[] = [
  { label: 'Users', path: paths.users, icon: IconUsers, permission: 'UserReader' },
  { label: 'Audit', path: paths.audit, icon: IconHistory, permission: 'AuditReader' },
  { label: 'API errors', path: paths.apiErrors, icon: IconBug, permission: 'ErrorAuditReader' },
  { label: 'Log files', path: paths.logFiles, icon: IconFileText, permission: 'LogFilesReader' },
  { label: 'Status', path: paths.status, icon: IconActivity, permission: 'StatusReader' },
  { label: 'Settings', path: paths.settings, icon: IconAdjustments, permission: 'SuperAdmin' },
];

const openTo = (user: User, places: Place[]) =>
  places.filter(({ permission }) => !permission || hasPermission(user, permission));

/** In the header, from a tablet up. On a phone these are in the menu too. */
export const headerPlaces = (user: User): Place[] => openTo(user, [activities, moderation]);

/** In the menu of the own picture. */
export const menuPlaces = (user: User): Place[] => [
  { label: 'My page', path: paths.member(user.id), icon: IconUserCircle },
  { label: 'Account', path: paths.account, icon: IconUserCog },
  ...openTo(user, [moderation]),
  ...(adminPlaces(user).length > 0 ? [administration] : []),
];

/** The pages of the administration that this person can open. They have a navigation of their own. */
export const adminPlaces = (user: User): Place[] => openTo(user, pagesOfAdministration);
