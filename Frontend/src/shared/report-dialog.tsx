import { Button, Radio, Stack, Textarea } from '@mantine/core';
import { useForm } from '@mantine/form';
import { IconFlag } from '@tabler/icons-react';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { type CreateReportDto, type ReportReason, reportsCreate } from '../api/generated';
import { reload } from '../api/reload';
import { Dialog } from './dialog';
import { Form } from './form/form';
import { maxLength } from './form/rules';
import { toasts } from './toasts';

const reasons: Record<ReportReason, string> = {
  Spam: 'Spam or advertising',
  Harassment: 'Harassment or threats',
  Inappropriate: 'Inappropriate content',
  Other: 'Something else',
};

interface Reported extends Pick<CreateReportDto, 'kind' | 'targetId'> {
  /** What it is, after the word "Report": "this activity", "Bob Lindgren". */
  name: string;
}

interface DialogProps extends Reported {
  opened: boolean;
  onClose: () => void;
}

/** Tells the moderators about an activity, a comment, a photo or a member. Nobody can report what is their own, so do not offer it there. */
export function ReportDialog({ opened, onClose, name, ...reported }: DialogProps) {
  return (
    <Dialog title={`Report ${name}`} opened={opened} onClose={onClose}>
      <ReportForm {...reported} onSent={onClose} />
    </Dialog>
  );
}

/** The button "Report" with its dialog. In a menu, use `ReportDialog` and an item of the menu. */
export function ReportButton(reported: Reported) {
  const [opened, setOpened] = useState(false);
  return (
    <>
      <Button
        variant="subtle"
        color="gray"
        leftSection={<IconFlag size={18} aria-hidden />}
        aria-label={`Report ${reported.name}`}
        onClick={() => setOpened(true)}
      >
        Report
      </Button>
      <ReportDialog {...reported} opened={opened} onClose={() => setOpened(false)} />
    </>
  );
}

function ReportForm({ kind, targetId, onSent }: Omit<Reported, 'name'> & { onSent: () => void }) {
  const client = useQueryClient();
  const form = useForm({
    initialValues: { reason: '', text: '' },
    validate: {
      reason: (value) => (value ? null : 'Choose a reason.'),
      text: maxLength(500),
    },
  });
  return (
    <Form
      form={form}
      submitLabel="Send report"
      actions={
        <Button variant="default" onClick={onSent}>
          Cancel
        </Button>
      }
      send={async ({ reason, text }) => {
        await reportsCreate({
          body: { kind, targetId, reason: reason as ReportReason, text: text.trim() || null },
        });
        toasts.done('Thank you. A moderator will look at it.');
        onSent();
        // Moderators report things too, and see the count in their menu.
        await reload(client, 'moderationGetSummary');
      }}
    >
      <Radio.Group label="What is wrong?" {...form.getInputProps('reason')}>
        <Stack gap={0}>
          {Object.entries(reasons).map(([value, label]) => (
            <Radio key={value} value={value} label={label} />
          ))}
        </Stack>
      </Radio.Group>
      <Textarea
        label="Tell the moderators more (optional)"
        description="At most 500 characters. Only moderators can read this."
        autosize
        minRows={3}
        maxRows={8}
        {...form.getInputProps('text')}
      />
    </Form>
  );
}
