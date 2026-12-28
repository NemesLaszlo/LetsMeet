import { Skeleton, Stack, Text, Title } from '@mantine/core';
import { useQuery } from '@tanstack/react-query';
import { Outlet, useParams } from 'react-router';
import type { ActivityDto } from '../../api/generated';
import {
  activitiesGetOptions,
  activitiesListAttendeesInfiniteOptions,
} from '../../api/generated/@tanstack/react-query.gen';
import { CategoryPicture } from '../../shared/category/category-picture';
import { byOffset, useParts } from '../../shared/list/parts';
import { MemberList } from '../../shared/member/member-list';
import { Page } from '../../shared/page';
import { QueryView } from '../../shared/states/query-view';
import { shownData } from '../../shared/states/shown-data';
import classes from './activity-page.module.css';
import { Facts } from './facts';

export function Component() {
  const { id } = useParams() as { id: string };
  const query = useQuery(activitiesGetOptions({ path: { id } }));
  const activity = shownData(query);
  return (
    <div className={activity && classes.layout}>
      <div className={activity && classes.title}>
        <Page
          title={activity?.title ?? 'Activity'}
          banner={
            activity && (
              <div className={classes.banner}>
                <CategoryPicture category={activity.category} shape="band" />
              </div>
            )
          }
        >
          {/* Only its states. The content is outside, because on a wide screen a part of it is next to the title. */}
          <QueryView query={query} loading={<Loading />}>
            {() => null}
          </QueryView>
        </Page>
      </div>
      {activity && (
        <>
          <Facts activity={activity} />
          <section className={classes.about} aria-labelledby="about">
            <Title order={2} id="about">
              About
            </Title>
            <Text className={classes.description}>{activity.description}</Text>
          </section>
          <Attendees activity={activity} />
          <div className={classes.comments}>
            {/* The comments are a feature of their own, see `routes.tsx`. */}
            <Outlet context={activity} />
          </div>
        </>
      )}
    </div>
  );
}

function Attendees({ activity: { id, attendeeCount } }: { activity: ActivityDto }) {
  const query = useParts(activitiesListAttendeesInfiniteOptions({ path: { id } }), byOffset);
  return (
    <section className={classes.attendees} aria-labelledby="attendees">
      <Title order={2} id="attendees">
        {attendeeCount} going
      </Title>
      <MemberList label="Who is going" query={query} />
    </section>
  );
}

function Loading() {
  return (
    <Stack>
      <Skeleton height={260} />
      <Skeleton height={180} />
    </Stack>
  );
}
