import { Button, Menu } from '@mantine/core';
import { IconChevronDown } from '@tabler/icons-react';
import { Link, matchPath, Navigate, NavLink, Outlet, useLocation } from 'react-router';
import { useUser } from '../shared/session/user-context';
import classes from './admin-layout.module.css';
import { ForbiddenPage } from './error-pages';
import { adminPlaces } from './navigation';

/** `/admin` leads to the first page of the administration that the person can open. */
export function FirstAdminPage() {
  const [first] = adminPlaces(useUser());
  return first ? <Navigate replace to={first.path} /> : <ForbiddenPage />;
}

/**
 * The administration with its own navigation: a row of links, and on a phone a button that opens the same list. It is also the guard of these
 * pages. A page without a place in `navigation.ts` stays closed, so none can be open by mistake.
 */
export function AdminLayout() {
  const { pathname } = useLocation();
  const places = adminPlaces(useUser());
  const current = places.find(({ path }) => matchPath({ path, end: false }, pathname));
  if (!current) return <ForbiddenPage />;
  // Somebody with a single page has nowhere else to go.
  if (places.length === 1) return <Outlet />;
  return (
    <>
      <nav aria-label="Administration" className={classes.navigation}>
        <div className={classes.row}>
          {places.map(({ label, path }) => (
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
              Administration: {current.label}
            </Button>
          </Menu.Target>
          <Menu.Dropdown>
            {places.map(({ label, path, icon: Icon }) => (
              <Menu.Item
                key={path}
                component={Link}
                to={path}
                aria-current={path === current.path ? 'page' : undefined}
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
