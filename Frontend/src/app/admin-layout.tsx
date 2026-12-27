import { Button, Menu } from '@mantine/core';
import { IconChevronDown } from '@tabler/icons-react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import classes from './admin-layout.module.css';
import { adminPlaces } from './navigation';

/** The administration with its own navigation: a row of links, and on a phone a button that opens the same list. */
export function AdminLayout() {
  const { pathname } = useLocation();
  const current = adminPlaces.find(({ path }) => pathname.startsWith(path));
  return (
    <>
      <nav aria-label="Administration" className={classes.navigation}>
        <div className={classes.row}>
          {adminPlaces.map(({ label, path }) => (
            <NavLink key={path} to={path} className={classes.place}>
              {label}
            </NavLink>
          ))}
        </div>
        <Menu width="target" position="bottom">
          <Menu.Target>
            <Button
              variant="default"
              fullWidth
              justify="space-between"
              rightSection={<IconChevronDown size={18} aria-hidden />}
              hiddenFrom="sm"
            >
              Administration: {current?.label}
            </Button>
          </Menu.Target>
          <Menu.Dropdown>
            {adminPlaces.map(({ label, path, icon: Icon }) => (
              <Menu.Item
                key={path}
                component={Link}
                to={path}
                aria-current={path === current?.path ? 'page' : undefined}
                className={classes.item}
                leftSection={<Icon size={20} aria-hidden />}
              >
                {label}
              </Menu.Item>
            ))}
          </Menu.Dropdown>
        </Menu>
      </nav>
      <Outlet />
    </>
  );
}
