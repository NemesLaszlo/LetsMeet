import { Paper } from '@mantine/core';
import { Outlet } from 'react-router';
import classes from './account-layout.module.css';
import { BrandLink } from './brand-link';
import { Footer } from './footer';

/** The frame of the pages for people who are not signed in. */
export function AccountLayout() {
  return (
    <div className={classes.frame}>
      <div className={classes.page}>
        <header className={classes.head}>
          <BrandLink />
        </header>
        <Paper component="main" className={classes.panel}>
          <Outlet />
        </Paper>
      </div>
      <Footer />
    </div>
  );
}
