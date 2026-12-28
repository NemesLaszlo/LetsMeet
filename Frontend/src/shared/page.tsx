import { Group, Text, Title } from '@mantine/core';
import type { ReactNode } from 'react';
import { useDocumentTitle } from './app-info';
import classes from './page.module.css';

interface Props {
  /** The heading and the title of the browser tab. While the data loads, say what kind of page it is, for example "Member". */
  title: string;
  description?: ReactNode;
  /** A picture above the heading. */
  banner?: ReactNode;
  /** A picture next to the heading. */
  picture?: ReactNode;
  /** The main action of the page, next to the heading. */
  actions?: ReactNode;
  children: ReactNode;
}

/** The frame of every page: one heading, which is there in every state, and the content. */
export function Page({ title, description, banner, picture, actions, children }: Props) {
  useDocumentTitle(title);
  return (
    <>
      {banner}
      <Group className={classes.head} justify="space-between" gap="sm">
        {picture}
        <div className={classes.texts}>
          <Title order={1} tabIndex={-1}>
            {title}
          </Title>
          {description && (
            <Text component="div" c="dimmed" mt={4}>
              {description}
            </Text>
          )}
        </div>
        {actions}
      </Group>
      {children}
    </>
  );
}
