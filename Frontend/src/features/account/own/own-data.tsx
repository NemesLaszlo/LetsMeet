import { Paper, Text, Title } from '@mantine/core';
import { ownDataExport } from '../../../api/generated';
import { BusyButton } from '../../../shared/busy-button';
import { saveFile } from '../../../shared/save-file';
import { toasts } from '../../../shared/toasts';
import { useAction } from '../../../shared/use-action';
import classes from './own-account.module.css';

/** The download of everything that the person has entered. */
export function OwnData() {
  const { run, busy } = useAction(async () => {
    const { data } = await ownDataExport({ parseAs: 'blob' });
    saveFile(data, 'application/zip', 'letsmeet-data.zip');
    toasts.done('Your data is in your downloads.');
  });
  return (
    <Paper component="section" className={classes.part} aria-labelledby="own-data">
      <Title order={2} size="h3" id="own-data">
        Your data
      </Title>
      <Text>
        Get a copy of what you have entered: your profile and photos, your activities, where you
        went, your comments and reports, and whom you follow. What others have written is not in it.
      </Text>
      <Text size="sm" c="dimmed">
        It is one ZIP file. With many photos it can take a moment.
      </Text>
      <div className={classes.action}>
        <BusyButton
          variant="default"
          busy={busy}
          busyText="Your file is being prepared and downloaded."
          showBusyText
          onClick={() => void run()}
        >
          Download my data
        </BusyButton>
      </div>
    </Paper>
  );
}
