import { Button, Skeleton, Stack } from '@mantine/core';
import { IconArrowLeft } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router';
import { moderationGetReportOptions } from '../../api/generated/@tanstack/react-query.gen';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { QueryView } from '../../shared/states/query-view';
import { shownData } from '../../shared/states/shown-data';
import { Decision } from './decision';
import classes from './moderation.module.css';
import { Result } from './result';
import { Statement } from './statement';
import { Subject } from './subject';
import { subjectOf } from './texts';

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

function Loading() {
  return (
    <Stack className={classes.report}>
      <Skeleton height={180} />
      <Skeleton height={140} />
      <Skeleton height={120} />
    </Stack>
  );
}
