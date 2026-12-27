import {
  Indicator,
  type MantineColorScheme,
  Menu,
  UnstyledButton,
  useMantineColorScheme,
} from '@mantine/core';
import { IconCalendarEvent, IconCheck, IconLogout } from '@tabler/icons-react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router';
import { server } from '../api/server';
import { Badge } from '../shared/badge';
import { MemberAvatar } from '../shared/member-avatar';
import { useOpenReports } from '../shared/open-reports';
import { paths } from '../shared/paths';
import { hasRole, signOut } from '../shared/session/session';
import { useUser } from '../shared/session/user-context';
import { useAction } from '../shared/use-action';
import { menuPlaces } from './navigation';
import classes from './user-menu.module.css';

const colorSchemes: { value: MantineColorScheme; label: string }[] = [
  { value: 'auto', label: 'Like the device' },
  { value: 'light', label: 'Light' },
  { value: 'dark', label: 'Dark' },
];

/** The menu of the own picture. The picture has a mark while reports wait for a moderator. */
export function UserMenu() {
  const user = useUser();
  const client = useQueryClient();
  const openReports = useOpenReports();
  const { colorScheme, setColorScheme } = useMantineColorScheme();
  const { data: photoId } = useQuery({
    queryKey: ['members', 'me', 'photo'],
    queryFn: ({ signal }) => server.ownPhotoId(signal),
  });
  const leaving = useAction(() => signOut(client));
  const label = `Menu of ${user.displayName}${openReports ? `, ${openReports} open reports` : ''}`;

  return (
    <Menu checkIcon={<IconCheck size={20} aria-hidden />}>
      <Menu.Target>
        <UnstyledButton className={classes.trigger} aria-label={label}>
          <Indicator disabled={!openReports} color="teal.5" size={12} offset={5} withBorder>
            <MemberAvatar name={user.displayName} photoId={photoId} size={36} />
          </Indicator>
        </UnstyledButton>
      </Menu.Target>
      <Menu.Dropdown className={classes.menu}>
        <Menu.Label className={classes.name}>{user.displayName}</Menu.Label>
        <Menu.Item
          component={Link}
          to={paths.activities}
          leftSection={<IconCalendarEvent size={20} aria-hidden />}
          hiddenFrom="sm"
        >
          Activities
        </Menu.Item>
        {menuPlaces(user.id)
          .filter(({ role = 'Member' }) => hasRole(user, role))
          .map(({ label, path, icon: Icon, counts }) => (
            <Menu.Item
              key={path}
              component={Link}
              to={path}
              leftSection={<Icon size={20} aria-hidden />}
              rightSection={counts && openReports > 0 && <Badge tone="accent">{openReports}</Badge>}
            >
              {label}
            </Menu.Item>
          ))}
        <Menu.Divider />
        <Menu.Label>Colors</Menu.Label>
        <Menu.RadioGroup
          value={colorScheme}
          onChange={(value) => setColorScheme(value as MantineColorScheme)}
        >
          {colorSchemes.map(({ value, label }) => (
            <Menu.RadioItem key={value} value={value}>
              {label}
            </Menu.RadioItem>
          ))}
        </Menu.RadioGroup>
        <Menu.Divider />
        <Menu.Item
          leftSection={<IconLogout size={20} aria-hidden />}
          onClick={() => void leaving.run()}
        >
          Sign out
        </Menu.Item>
      </Menu.Dropdown>
    </Menu>
  );
}
