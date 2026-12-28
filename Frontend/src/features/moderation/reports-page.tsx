import { SegmentedControl, Skeleton, Stack } from '@mantine/core';
import { IconCircleCheck } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { Link, useSearchParams } from 'react-router';
import type { ReportState, ReportSummaryDto } from '../../api/generated';
import { moderationListReportsOptions } from '../../api/generated/@tanstack/react-query.gen';
import { dayAndClock, readerZone } from '../../shared/activity/time';
import { DataTable } from '../../shared/data-table';
import { Page } from '../../shared/page';
import { Pager } from '../../shared/pager';
import { paths } from '../../shared/paths';
import { reportReasons } from '../../shared/report-reasons';
import { QueryView } from '../../shared/states/query-view';
import { StatePanel } from '../../shared/states/state-panel';
import { usePageNumber } from '../../shared/use-page-number';
import classes from './moderation.module.css';
import { subjectOf } from './texts';

const pageSize = 20;

export function Component() {
  const [search, setSearch] = useSearchParams();
  const state: ReportState = search.get('show') === 'closed' ? 'Closed' : 'Open';
  const page = usePageNumber();
  const query = useQuery(
    moderationListReportsOptions({
      query: { state, offset: (page - 1) * pageSize, count: pageSize },
    }),
  );
  return (
    <Page title="Moderation" description="What members have reported, the oldest first.">
      <Stack>
        <SegmentedControl
          className={classes.filter}
          aria-label="Which reports"
          value={state}
          onChange={(value) => setSearch(value === 'Closed' ? { show: 'closed' } : {})}
          data={[
            { value: 'Open', label: 'Open' },
            { value: 'Closed', label: 'Closed' },
          ]}
        />
        <QueryView query={query} loading={<Loading />}>
          {({ items, totalItemCount }) =>
            totalItemCount === 0 ? (
              <Empty state={state} />
            ) : (
              <div>
                <Reports rows={items} state={state} />
                <Pager total={totalItemCount} pageSize={pageSize} />
              </div>
            )
          }
        </QueryView>
      </Stack>
    </Page>
  );
}

function Reports({ rows, state }: { rows: ReportSummaryDto[]; state: ReportState }) {
  return (
    <DataTable
      label={`${state} reports`}
      rows={rows}
      id={({ id }) => id}
      columns={[
        {
          label: 'What',
          show: (report) => (
            <Link to={paths.report(report.id)} className={classes.link}>
              {subjectOf(report)}
            </Link>
          ),
        },
        { label: 'Reason', show: ({ reason }) => reportReasons[reason] },
        {
          label: 'Reported',
          show: ({ createdAt }) => (
            <time dateTime={createdAt}>{dayAndClock(createdAt, readerZone())}</time>
          ),
        },
      ]}
    />
  );
}

function Empty({ state }: { state: ReportState }) {
  return state === 'Open' ? (
    <StatePanel icon={IconCircleCheck} title="No open reports">
      Nobody waits for a decision.
    </StatePanel>
  ) : (
    <StatePanel icon={IconCircleCheck} title="No closed reports">
      A report is here after a moderator has decided about it.
    </StatePanel>
  );
}

function Loading() {
  return (
    <Stack>
      <Skeleton height={56} />
      <Skeleton height={56} />
      <Skeleton height={56} />
    </Stack>
  );
}
