import { Paper, Text, Title } from '@mantine/core';
import type { ReportDto } from '../../api/generated';
import { dayAndClock, readerZone } from '../../shared/activity/time';
import { MemberCard } from '../../shared/member/member-card';
import { reportReasons } from '../../shared/report-reasons';
import { useUser } from '../../shared/session/user-context';
import classes from './moderation.module.css';

/** Who reported it and why. */
export function Statement({ report }: { report: ReportDto }) {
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
