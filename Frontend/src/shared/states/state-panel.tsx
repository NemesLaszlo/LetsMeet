import { Stack, Text, Title } from '@mantine/core';
import type { Icon } from '@tabler/icons-react';
import type { ReactNode } from 'react';
import classes from './states.module.css';

interface Props {
  icon: Icon;
  title: string;
  /** One or two sentences: what this means and what to do next. */
  children?: ReactNode;
  /** A button for the next step, when there is one. */
  action?: ReactNode;
}

/** An empty list, or what stands in the place of content that is not there. */
export function StatePanel({ icon: Icon, title, children, action }: Props) {
  return (
    <Stack className={classes.panel} align="center" gap="xs">
      <Icon size={32} stroke={1.5} className={classes.icon} aria-hidden />
      <Title order={2} size="h3">
        {title}
      </Title>
      {children && (
        <Text component="div" c="dimmed" maw="30rem">
          {children}
        </Text>
      )}
      {action && <div className={classes.action}>{action}</div>}
    </Stack>
  );
}
