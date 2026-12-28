import { Anchor, Paper, Text, Title } from '@mantine/core';
import { Link } from 'react-router';
import type { ReportDto } from '../../api/generated';
import { paths } from '../../shared/paths';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { Choices } from './choices';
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
