import type { ReactNode } from 'react';
import classes from './badge.module.css';

interface Props {
  /** `accent` for what waits for somebody, `danger` for what is wrong or canceled. */
  tone?: 'neutral' | 'accent' | 'danger';
  children: ReactNode;
}

/** The one badge of the application: a short state or a count. */
export function Badge({ tone = 'neutral', children }: Props) {
  return (
    <span className={classes.badge} data-tone={tone}>
      {children}
    </span>
  );
}
