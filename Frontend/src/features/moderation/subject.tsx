import { Anchor, Paper, Text, Title } from '@mantine/core';
import { Link } from 'react-router';
import type { ReportDto } from '../../api/generated';
import { MemberCard } from '../../shared/member/member-card';
import { Photo } from '../../shared/member/photo';
import { paths } from '../../shared/paths';
import classes from './moderation.module.css';

/** What was reported, as it is now. */
export function Subject({ report: { kind, reportedMember, target } }: { report: ReportDto }) {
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
