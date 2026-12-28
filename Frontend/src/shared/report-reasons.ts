import type { ReportReason } from '../api/generated';

export const reportReasons: Record<ReportReason, string> = {
  Spam: 'Spam or advertising',
  Harassment: 'Harassment or threats',
  Inappropriate: 'Inappropriate content',
  Other: 'Something else',
};
