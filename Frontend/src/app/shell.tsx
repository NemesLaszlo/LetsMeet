import { ActionIcon, Button } from '@mantine/core';
import { useNetwork } from '@mantine/hooks';
import { IconPlus } from '@tabler/icons-react';
import type { MouseEvent } from 'react';
import { Link, NavLink, Outlet } from 'react-router';
import { Badge } from '../shared/badge';
import { useOpenReports } from '../shared/open-reports';
import { paths } from '../shared/paths';
import { hasRole } from '../shared/session/session';
import { useUser } from '../shared/session/user-context';
import { BrandLink } from './brand-link';
import { Footer } from './footer';
import { headerPlaces } from './navigation';
import classes from './shell.module.css';
import { UserMenu } from './user-menu';

/** The frame of all pages for signed-in people: the header with the navigation, and the page. */
export function Shell() {
  return (
    <div className={classes.frame}>
      <a className={classes.skip} href="#main" onClick={skipToContent}>
        Skip to content
      </a>
      <header className={classes.header}>
        <div className={classes.bar}>
          <BrandLink />
          <HeaderNavigation />
          <div className={classes.end}>
            <Button
              component={Link}
              to={paths.newActivity}
              leftSection={<IconPlus size={18} aria-hidden />}
              visibleFrom="sm"
            >
              New activity
            </Button>
            <ActionIcon
              component={Link}
              to={paths.newActivity}
              variant="filled"
              color="navy"
              aria-label="New activity"
              hiddenFrom="sm"
            >
              <IconPlus size={22} aria-hidden />
            </ActionIcon>
            <UserMenu />
          </div>
        </div>
      </header>
      <OfflineLine />
      <main id="main" className={classes.main} tabIndex={-1}>
        <Outlet />
      </main>
      <Footer />
    </div>
  );
}

function HeaderNavigation() {
  const user = useUser();
  const openReports = useOpenReports();
  return (
    <nav className={classes.places} aria-label="Main">
      {headerPlaces
        .filter(({ role = 'Member' }) => hasRole(user, role))
        .map(({ label, path, counts }) => (
          <NavLink key={path} to={path} className={classes.place}>
            {label}
            {counts && openReports > 0 && (
              <Badge tone="accent">
                {openReports}
                <span className={classes.hidden}> open reports</span>
              </Badge>
            )}
          </NavLink>
        ))}
    </nav>
  );
}

function OfflineLine() {
  const { online } = useNetwork();
  return (
    <div role="status" className={classes.offline}>
      {!online && <p>You are offline. What you see may be out of date.</p>}
    </div>
  );
}

/** Without this, the browser would add `#main` to the address, and the back button would only take it away again. */
function skipToContent(event: MouseEvent): void {
  event.preventDefault();
  document.getElementById('main')?.focus();
}
