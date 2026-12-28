import { Anchor, Button, Group, Paper, Text, Title } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import {
  moderationClearBio,
  moderationCloseReport,
  type ReportDto,
  type ReportResolution,
} from '../../api/generated';
import { reload } from '../../api/reload';
import { confirm } from '../../shared/confirm';
import { paths } from '../../shared/paths';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';
import classes from './moderation.module.css';
import { kindNames } from './texts';

/** What a moderator can do about an open report. Only an administrator decides about one that is about themselves. */
export function Decision({ report }: { report: ReportDto }) {
  const { kind, reportedMember } = report;
  const user = useUser();
  const mayDecide = reportedMember?.id !== user.id || hasPermission(user, 'SuperAdmin');
  return (
    <Paper component="section" className={classes.part} aria-labelledby="decision">
      <Title order={2} size="h3" id="decision">
        Decision
      </Title>
      {mayDecide ? (
        <>
          <Text>
            Your decision also closes every other open report about the same{' '}
            {kindNames[kind].toLowerCase()}.
          </Text>
          <Choices report={report} />
          {kind === 'Member' && <DisableAccount />}
        </>
      ) : (
        <Text>Another moderator or an administrator decides about this report.</Text>
      )}
    </Paper>
  );
}

function Choices({ report: { id, kind, targetId, target } }: { report: ReportDto }) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const thing = kindNames[kind].toLowerCase();
  const [isCleared, setIsCleared] = useState(false);
  const next = useRef<HTMLButtonElement>(null);

  // The button that cleared the text is gone, and the next step is this one.
  useEffect(() => {
    if (isCleared) next.current?.focus();
  }, [isCleared]);

  /** Also after a refusal: another moderator may have been faster, and the page should show what they decided. */
  const reloadAll = () =>
    reload(
      client,
      'moderationGetReport',
      'moderationListReports',
      'moderationGetSummary',
      'activitiesGet',
      'activitiesList',
      'memberActivitiesList',
      'membersGet',
    );

  // One action for all buttons, so that two decisions cannot race.
  const { run, busy } = useAction(async (choice: ReportResolution | 'ClearText') => {
    if (choice === 'Removed' && !(await askToRemove(thing))) return;
    if (choice === 'ClearText' && !(await askToClear())) return;
    try {
      if (choice === 'ClearText') {
        // Not the id of `reportedMember`, which is missing while the account is disabled.
        await moderationClearBio({ path: { id: targetId } });
        setIsCleared(true);
      } else {
        await moderationCloseReport({ path: { id }, body: { resolution: choice } });
        await navigate(paths.moderation);
        toasts.done('The report is closed.');
      }
    } finally {
      await reloadAll();
    }
  });
  const press = (choice: Parameters<typeof run>[0]) => ({
    onClick: () => void run(choice),
    'aria-disabled': busy,
  });

  if (isCleared) {
    return (
      <>
        <Text role="status">The text is cleared. Now close the report.</Text>
        <Group>
          <Button ref={next} {...press('Handled')}>
            Close as handled
          </Button>
        </Group>
      </>
    );
  }
  return (
    <Group gap="xs">
      <Button variant="default" {...press('Dismissed')}>
        Nothing is wrong
      </Button>
      <Button variant="default" {...press('Handled')}>
        I took care of it
      </Button>
      {kind === 'Member' && target?.text && (
        <Button color="red" {...press('ClearText')}>
          Clear text
        </Button>
      )}
      {kind !== 'Member' && target && (
        <Button color="red" {...press('Removed')}>
          Remove {thing}
        </Button>
      )}
    </Group>
  );
}

function DisableAccount() {
  if (!hasPermission(useUser(), 'UserAdmin')) {
    return (
      <Text c="dimmed">If that is not enough, ask an administrator to disable the account.</Text>
    );
  }
  return (
    <Text>
      If that is not enough, disable the account on the page{' '}
      <Anchor component={Link} to={paths.users} underline="always">
        Users
      </Anchor>
      .
    </Text>
  );
}

function askToRemove(thing: string): Promise<boolean> {
  return confirm({
    title: `Remove this ${thing}?`,
    text: `The ${thing} is gone for good, and the report is closed. This cannot be undone.`,
    confirm: `Remove ${thing}`,
    danger: true,
  });
}

function askToClear(): Promise<boolean> {
  return confirm({
    title: 'Clear this text?',
    text: 'What the member wrote about themselves is gone for good. The member can write something new.',
    confirm: 'Clear text',
    danger: true,
  });
}
