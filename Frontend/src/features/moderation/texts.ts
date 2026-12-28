import type { ReportKind, ReportResolution, ReportSummaryDto } from '../../api/generated';

export const kindNames: Record<ReportKind, string> = {
  Activity: 'Activity',
  Comment: 'Comment',
  Photo: 'Photo',
  Member: 'Member',
};

export const resolutionTexts: Record<ReportResolution, string> = {
  None: 'Nobody has decided yet.',
  Dismissed: 'There was nothing wrong.',
  Removed: 'It was removed.',
  Handled: 'It was handled.',
  AccountDeleted: 'The account was deleted before anybody decided.',
};

/** "Comment by Mia Castellanos". The name is missing when the account is disabled or deleted. */
export function subjectOf({
  kind,
  reportedMember,
}: Pick<ReportSummaryDto, 'kind' | 'reportedMember'>): string {
  if (!reportedMember) return kindNames[kind];
  const word = { Activity: 'by', Comment: 'by', Photo: 'of', Member: '' }[kind];
  return [kindNames[kind], word, reportedMember.displayName].filter(Boolean).join(' ');
}
