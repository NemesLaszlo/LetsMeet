import type { ReportKind, ReportReason, ReportResolution } from '../../api/generated';
import { people } from '../people';
import { activityId } from './activities';

/** A report as the server stores it. */
export interface DemoReport {
  id: string;
  kind: ReportKind;
  targetId: string;
  reason: ReportReason;
  text: string;
  reporterId: string | null;
  reportedMemberId: string | null;
  resolution: ReportResolution;
  createdAt: string;
  closedAt: string | null;
}

export const reportId = (number: number) =>
  `0198f000-0000-7000-8000-000000009${String(number).padStart(3, '0')}`;

const person = (name: string) => people.find(({ userName }) => userName === name)!;
const hoursAgo = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString();

type Row = [
  hours: number,
  kind: ReportKind,
  targetId: string,
  about: string | null,
  reason: ReportReason,
  by: string | null,
  text: string,
  resolution?: ReportResolution,
];

const rows: Row[] = [
  [
    50,
    'Comment',
    '0198f000-0000-7000-8000-000003000004',
    'mia',
    'Spam',
    'jane',
    'This looks like advertising for a guided tour.',
  ],
  [31, 'Activity', activityId(8), 'jane', 'Other', 'tom', ''],
  [30, 'Photo', person('bob').mainPhotoId!, 'bob', 'Inappropriate', 'zoe', 'This is not Bob.'],
  [6, 'Member', person('jane').id, 'jane', 'Harassment', null, 'Rude to everybody.\n\nAgain.'],
  [2, 'Member', person('sam').id, 'sam', 'Other', 'leo', 'Removed my comment for no reason.'],
  [300, 'Activity', activityId(4), 'jane', 'Spam', 'leo', '', 'Dismissed'],
  [200, 'Comment', 'gone', null, 'Harassment', 'zoe', 'He threatened me.', 'Removed'],
];

export function demoReports(): DemoReport[] {
  return rows.map(
    ([hours, kind, targetId, about, reason, by, text, resolution = 'None'], index) => ({
      id: reportId(index + 1),
      kind,
      targetId,
      reason,
      text,
      reporterId: by && person(by).id,
      reportedMemberId: about && person(about).id,
      resolution,
      createdAt: hoursAgo(hours),
      closedAt: resolution === 'None' ? null : hoursAgo(hours - 5),
    }),
  );
}
