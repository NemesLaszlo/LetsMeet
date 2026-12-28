import { Anchor, Button, Paper, Skeleton, Stack, Text, Title } from '@mantine/core';
import { IconArrowLeft } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router';
import type { ReportDto } from '../../api/generated';
import { moderationGetReportOptions } from '../../api/generated/@tanstack/react-query.gen';
import { dayAndClock, readerZone } from '../../shared/activity/time';
import { MemberCard } from '../../shared/member/member-card';
import { Photo } from '../../shared/member/photo';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { reportReasons } from '../../shared/report-reasons';
import { useUser } from '../../shared/session/user-context';
import { QueryView } from '../../shared/states/query-view';
import { shownData } from '../../shared/states/shown-data';
import { Decision } from './decision';
import classes from './moderation.module.css';
import { resolutionTexts, subjectOf } from './texts';

export function Component() {
  const { id } = useParams() as { id: string };
  const query = useQuery(moderationGetReportOptions({ path: { id } }));
  const report = shownData(query);
  return (
    <Page
      title="Report"
      description={report && subjectOf(report)}
      actions={
        <Button
          component={Link}
          to={paths.moderation}
          variant="subtle"
          leftSection={<IconArrowLeft size={18} aria-hidden />}
        >
          All reports
        </Button>
      }
    >
      <QueryView query={query} loading={<Loading />}>
        {(report) => (
          <Stack className={classes.report}>
            <Subject report={report} />
            <Statement report={report} />
            {report.state === 'Open' ? (
              <Decision key={report.id} report={report} />
            ) : (
              <Result report={report} />
            )}
          </Stack>
        )}
      </QueryView>
    </Page>
  );
}

/** What was reported, as it is now. */
function Subject({ report: { kind, reportedMember, target } }: { report: ReportDto }) {
  return (
    <Paper component="section" className={classes.part} aria-labelledby="subject">
      <Title order={2} size="h3" id="subject">
        What was reported
      </Title>
      {reportedMember ? (
        <MemberCard member={reportedMember} />
      ) : (
        <Text c="dimmed">The account is disabled or deleted.</Text>
      )}
      {target ? (
        <>
          {target.title && (
            <Text fw={600}>
              {kind === 'Comment' && 'On '}
              {target.activityId ? (
                <Anchor component={Link} to={paths.activity(target.activityId)} fw={600}>
                  {target.title}
                </Anchor>
              ) : (
                target.title
              )}
            </Text>
          )}
          {target.photoId && (
            <div className={classes.photo}>
              <Photo
                id={target.photoId}
                alt={`Photo of ${reportedMember?.displayName ?? 'a member'}`}
              />
            </div>
          )}
          {kind === 'Photo' && !target.photoId && (
            <Text c="dimmed">The photo cannot be shown while the account is disabled.</Text>
          )}
          {target.text ? (
            <Text className={classes.text}>{target.text}</Text>
          ) : (
            kind === 'Member' && (
              <Text c="dimmed">There is no text on the page of this member.</Text>
            )
          )}
          <Text size="sm" c="dimmed">
            This is how it looks now. It may have been changed since it was reported.
          </Text>
        </>
      ) : (
        <Text c="dimmed">It no longer exists.</Text>
      )}
    </Paper>
  );
}

/** Who reported it and why. */
function Statement({ report }: { report: ReportDto }) {
  const { reason, text, reporter, reportedMember, createdAt } = report;
  const isAboutReader = reportedMember?.id === useUser().id;
  return (
    <Paper component="section" className={classes.part} aria-labelledby="statement">
      <Title order={2} size="h3" id="statement">
        Why
      </Title>
      <Text fw={600}>{reportReasons[reason]}</Text>
      {text && <Text className={classes.text}>{text}</Text>}
      <Text size="sm" c="dimmed">
        {dayAndClock(createdAt, readerZone())}
      </Text>
      {isAboutReader ? (
        <Text>
          This report is about you. That is why you do not see who sent it or what they wrote.
        </Text>
      ) : reporter ? (
        <MemberCard member={reporter} note="Reported it" />
      ) : (
        <Text c="dimmed">The account of the person who reported it is disabled or deleted.</Text>
      )}
    </Paper>
  );
}

function Result({ report: { resolution, closedAt } }: { report: ReportDto }) {
  return (
    <Paper component="section" className={classes.part} aria-labelledby="result">
      <Title order={2} size="h3" id="result">
        Closed
      </Title>
      <Text>{resolutionTexts[resolution]}</Text>
      {closedAt && (
        <Text size="sm" c="dimmed">
          {dayAndClock(closedAt, readerZone())}
        </Text>
      )}
    </Paper>
  );
}

function Loading() {
  return (
    <Stack className={classes.report}>
      <Skeleton height={180} />
      <Skeleton height={140} />
      <Skeleton height={120} />
    </Stack>
  );
}
