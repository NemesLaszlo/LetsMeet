import { Text, Title } from '@mantine/core';
import { Link } from 'react-router';
import type { ActivitySummaryDto } from '../../api/generated';
import { Badge } from '../badge';
import { CategoryPicture } from '../category/category-picture';
import { MemberAvatar } from '../member/member-avatar';
import { paths } from '../paths';
import classes from './activity-card.module.css';
import { clock, readerZone, shortDay, timeAtPlace } from './time';

interface Props {
  activity: ActivitySummaryDto;
  /** Where the list has no headings with the day. */
  withDay?: boolean;
}

/** An activity in a list. All of it can be pressed and leads to its page. The time is the one of the reader. */
export function ActivityCard({ activity, withDay }: Props) {
  const { id, title, category, startsAt, timeZone, venue, city, canceled, host } = activity;
  const zone = readerZone();
  const atPlace = timeAtPlace(startsAt, timeZone, zone);
  return (
    <article className={classes.card} data-canceled={canceled || undefined}>
      <CategoryPicture category={category} shape="tile" />
      <div className={classes.texts}>
        <div className={classes.head}>
          <Title order={3} className={classes.title}>
            <Link to={paths.activity(id)}>{title}</Link>
          </Title>
          <State activity={activity} />
        </div>
        <Text>
          <time dateTime={startsAt} className={classes.time}>
            {withDay && `${shortDay(startsAt, zone)}, `}
            {clock(startsAt, zone)}
          </time>
          {atPlace && (
            <Text span c="dimmed">
              {' '}
              ({atPlace})
            </Text>
          )}
        </Text>
        <Text c="dimmed">
          {venue}, {city}
        </Text>
        <div className={classes.people}>
          <span className={classes.faces}>
            {activity.attendees.map((attendee) => (
              <MemberAvatar
                key={attendee.id}
                name={attendee.displayName}
                photoId={attendee.mainPhotoId}
                size={28}
              />
            ))}
          </span>
          <Text size="sm" c="dimmed">
            {activity.attendeeCount} going · Hosted by {activity.isHost ? 'you' : host.displayName}
          </Text>
        </div>
      </div>
    </article>
  );
}

/** What matters most to the reader. The host always goes, so "Hosting" says enough. */
function State({ activity: { canceled, isHost, isGoing } }: Pick<Props, 'activity'>) {
  if (canceled) return <Badge tone="danger">Canceled</Badge>;
  if (isHost) return <Badge tone="accent">Hosting</Badge>;
  if (isGoing) return <Badge tone="accent">Going</Badge>;
  return null;
}
