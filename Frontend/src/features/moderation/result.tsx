import { Paper, Text, Title } from '@mantine/core';
import type { ReportDto } from '../../api/generated';
import { dayAndClock, readerZone } from '../../shared/activity/time';
import classes from './moderation.module.css';
import { resolutionTexts } from './texts';

/** What was decided about a closed report. */
export function Result({ report: { resolution, closedAt } }: { report: ReportDto }) {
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
