import {
  Anchor,
  Button,
  Checkbox,
  Container,
  Group,
  Paper,
  Radio,
  SegmentedControl,
  Select,
  SimpleGrid,
  Skeleton,
  Stack,
  Switch,
  Text,
  Textarea,
  TextInput,
  Title,
} from '@mantine/core';
import { DatePicker, DateTimePicker } from '@mantine/dates';
import { useForm } from '@mantine/form';
import { IconCalendarOff } from '@tabler/icons-react';
import { type ReactNode, useState } from 'react';
import { AppError } from '../../src/api/app-error';
import type { ActivitySummaryDto, MemberCardDto } from '../../src/api/generated';
import { ActivityCard } from '../../src/shared/activity/activity-card';
import { Badge } from '../../src/shared/badge';
import { categories } from '../../src/shared/category/categories';
import { CategoryPicture } from '../../src/shared/category/category-picture';
import { confirm } from '../../src/shared/confirm';
import { DataTable } from '../../src/shared/data-table';
import { Dialog } from '../../src/shared/dialog';
import { Form } from '../../src/shared/form/form';
import { PasswordField } from '../../src/shared/form/password-field';
import { maxLength, required, rules } from '../../src/shared/form/rules';
import { FollowButton } from '../../src/shared/member/follow-button';
import { MemberAvatar } from '../../src/shared/member/member-avatar';
import { MemberCard } from '../../src/shared/member/member-card';
import { Page } from '../../src/shared/page';
import { Pager } from '../../src/shared/pager';
import { PermissionMatrix } from '../../src/shared/permissions/permission-matrix';
import { permissionTexts } from '../../src/shared/permissions/texts';
import { ReportButton } from '../../src/shared/report-dialog';
import { UserContext } from '../../src/shared/session/user-context';
import { ErrorPanel } from '../../src/shared/states/error-panel';
import { StatePanel } from '../../src/shared/states/state-panel';
import { toasts } from '../../src/shared/toasts';

const failed = new AppError('server', { requestId: '0HNA7QK2M4T1C:0000002B' });

/** Every shared part once, for the browser tests and for whoever builds a page. It is not in the build of the application. */
export function Parts() {
  return (
    <Container component="main" size="lg" py="lg">
      <Page title="Shared parts" description="What the pages are made of.">
        <Stack gap="xl">
          <Section title="Buttons and badges">
            <Group>
              <Button>Save</Button>
              <Button variant="default">Cancel</Button>
              <Button variant="subtle">Show more</Button>
              <Button color="red">Delete</Button>
              <Button disabled>Not now</Button>
              <Button component="a" href="/activities" variant="default">
                Link as a button
              </Button>
              <Anchor>A link</Anchor>
            </Group>
            <Group>
              <Badge>Member</Badge>
              <Badge tone="accent">3</Badge>
              <Badge tone="danger">Canceled</Badge>
            </Group>
          </Section>
          <Section title="Dialogs and messages">
            <Dialogs />
          </Section>
          <Section title="Form">
            <FieldsForm />
          </Section>
          <Section title="Other fields">
            <SimpleGrid cols={{ base: 1, md: 2 }}>
              <div>
                <Checkbox label="Remember this" defaultChecked />
                <Switch label="Mail me about my activities" defaultChecked />
                <Radio.Group label="Reason">
                  <Radio value="spam" label="Spam" />
                  <Radio value="other" label="Something else" />
                </Radio.Group>
              </div>
              <DatePicker defaultDate="2027-01-01" defaultValue="2027-01-14" />
            </SimpleGrid>
            <SegmentedControl
              aria-label="Which activities"
              data={['All', 'Going', 'Hosting']}
              fullWidth
            />
          </Section>
          <Section title="Table and pages">
            <DataTable
              label="Users"
              rows={rows}
              id={({ name }) => name}
              columns={[
                {
                  label: 'Name',
                  show: ({ name, photo }) => (
                    <Group gap="sm" wrap="nowrap">
                      <MemberAvatar name={name} photoId={photo} />
                      <span>{name}</span>
                    </Group>
                  ),
                },
                { label: 'Email', show: ({ email }) => email },
                { label: 'Permission', show: ({ holds }) => <Badge>{holds}</Badge> },
                { label: 'Comments', show: ({ comments }) => comments, align: 'end' },
              ]}
              actions={({ name }) => (
                <Button variant="subtle" aria-label={`Edit ${name}`}>
                  Edit
                </Button>
              )}
            />
            <Pager total={42} pageSize={20} />
          </Section>
          <Section title="Activities and members">
            <UserContext value={reader}>
              <Cards />
            </UserContext>
          </Section>
          <Section title="Permissions">
            <Permissions />
          </Section>
          <Section title="Categories">
            <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }}>
              {categories.map((category) => (
                <Stack key={category} gap="xs">
                  <CategoryPicture category={category} shape="band" />
                  <Group gap="sm">
                    <CategoryPicture category={category} shape="tile" />
                    {category}
                  </Group>
                </Stack>
              ))}
            </SimpleGrid>
          </Section>
          <Section title="States">
            <SimpleGrid cols={{ base: 1, md: 2 }}>
              <Paper>
                <StatePanel
                  icon={IconCalendarOff}
                  title="No activities on this day"
                  action={<Button>New activity</Button>}
                >
                  Pick another day, or plan something yourself.
                </StatePanel>
              </Paper>
              <Paper>
                <ErrorPanel error={failed} retry={() => undefined} />
              </Paper>
              <Paper>
                <ErrorPanel error={new AppError('offline')} retry={() => undefined} />
              </Paper>
              <Paper>
                <ErrorPanel error={new AppError('notFound')} />
              </Paper>
            </SimpleGrid>
            <Skeleton height={68} />
          </Section>
        </Stack>
      </Page>
    </Container>
  );
}

const rows = [
  {
    name: 'Ava Moreno',
    email: 'ava@example.com',
    holds: 'Administrator',
    comments: 12,
    photo: 'ava',
  },
  {
    name: 'Tom Adeyemi',
    email: 'tom@example.com',
    holds: 'Basic access',
    comments: 4,
    photo: null,
  },
  {
    name: 'Maximiliana Featherstonehaugh-Wolfeschlegelstein',
    email: 'maximiliana.featherstonehaugh-wolfeschlegelstein@example.com',
    holds: 'Moderator',
    comments: 1088,
    photo: 'mia',
  },
];

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Stack component="section">
      <Title order={2}>{title}</Title>
      {children}
    </Stack>
  );
}

function FieldsForm() {
  const form = useForm({
    initialValues: { title: '', text: '', password: '', zone: 'Europe/Budapest', start: '' },
    validate: {
      title: rules(required('Enter a title.'), maxLength(100)),
      start: (value: string | null) => (value ? null : 'Pick a day and a time.'),
    },
  });
  return (
    <Form
      form={form}
      submitLabel="Save"
      actions={<Button variant="default">Cancel</Button>}
      send={() => Promise.reject(failed)}
    >
      <TextInput label="Title" placeholder="Museum night" {...form.getInputProps('title')} />
      <Textarea
        label="Description (optional)"
        description="At most 4000 characters"
        autosize
        minRows={3}
        {...form.getInputProps('text')}
      />
      <SimpleGrid cols={{ base: 1, sm: 2 }}>
        <DateTimePicker
          label="Start"
          defaultDate="2027-01-01"
          valueFormat="ddd, MMM D, YYYY h:mm A"
          {...form.getInputProps('start')}
        />
        <Select
          label="Time zone"
          searchable
          data={['America/New_York', 'Asia/Tokyo', 'Europe/Budapest', 'Europe/London']}
          {...form.getInputProps('zone')}
        />
      </SimpleGrid>
      <PasswordField label="Password" {...form.getInputProps('password')} />
    </Form>
  );
}

const permissions = Object.keys(permissionTexts);
/** In an application this list comes from the server. */
const offered = permissions.map((name) => {
  if (name === 'SuperAdmin') return { name, includes: permissions.filter((one) => one !== name) };
  if (name === 'UserAdmin') return { name, includes: ['Public', 'UserReader'] };
  return { name, includes: name === 'Public' ? [] : ['Public'] };
});

const [ava, tom, mia] = rows.map(({ name, photo }): MemberCardDto => ({
  id: name,
  userName: name,
  displayName: name,
  mainPhotoId: photo,
})) as [MemberCardDto, MemberCardDto, MemberCardDto];
const reader = { ...ava, email: null, emailConfirmed: false, permissions: ['Public'] };
const museum: ActivitySummaryDto = {
  id: '1',
  title: 'Museum night',
  excerpt: '',
  category: 'Culture',
  city: 'Budapest',
  venue: 'National Museum, main entrance',
  startsAt: '2031-01-14T17:00:00Z',
  timeZone: 'Europe/Budapest',
  canceled: false,
  host: tom,
  attendeeCount: 12,
  attendees: [tom, ava, mia],
  isGoing: true,
  isHost: false,
};

function Cards() {
  return (
    <>
      <SimpleGrid cols={{ base: 1, md: 2 }}>
        <ActivityCard activity={museum} withDay />
        <ActivityCard
          activity={{
            ...museum,
            title: 'A walk over the Brooklyn Bridge with a long breakfast on the other side of it',
            category: 'Travel',
            city: 'New York',
            venue: 'City Hall Park',
            timeZone: 'America/New_York',
            host: ava,
            isHost: true,
          }}
          withDay
        />
        <ActivityCard
          activity={{ ...museum, category: 'Film', canceled: true, attendeeCount: 1, host: mia }}
        />
      </SimpleGrid>
      <Paper px="md" py="xs">
        <MemberCard member={ava} note="Host" />
        <MemberCard member={tom} action={<FollowButton member={tom} isFollowing={false} />} />
        <MemberCard member={mia} action={<FollowButton member={mia} isFollowing />} />
      </Paper>
      <Group>
        <ReportButton kind="Activity" targetId="1" name="this activity" />
      </Group>
    </>
  );
}

function Permissions() {
  const [value, setValue] = useState(['AuditReader']);
  const matrix = <PermissionMatrix offered={offered} value={value} onChange={setValue} />;
  const [opened, setOpened] = useState(false);
  return (
    <>
      {matrix}
      <Button variant="default" onClick={() => setOpened(true)} w="fit-content">
        Open them in a dialog
      </Button>
      <Dialog
        title="Permissions of Ida Novak"
        size="xl"
        opened={opened}
        onClose={() => setOpened(false)}
      >
        {matrix}
      </Dialog>
    </>
  );
}

function Dialogs() {
  const [opened, setOpened] = useState(false);
  const [answer, setAnswer] = useState<boolean>();
  return (
    <>
      <Group>
        <Button
          variant="default"
          onClick={() =>
            void confirm({
              title: 'Delete “Museum night”?',
              text: 'The activity goes away with its comments, and the 12 people who are going get an email. This cannot be undone.',
              confirm: 'Delete activity',
              cancel: 'Keep it',
              danger: true,
            }).then(setAnswer)
          }
        >
          Ask
        </Button>
        <Button variant="default" onClick={() => setOpened(true)}>
          Open dialog
        </Button>
        <Button variant="default" onClick={() => toasts.done('Your changes are saved.')}>
          Say done
        </Button>
        <Button variant="default" onClick={() => toasts.failed(failed)}>
          Say failed
        </Button>
        {answer !== undefined && <Text role="status">Answer: {answer ? 'yes' : 'no'}</Text>}
      </Group>
      <Dialog title="Report this activity" opened={opened} onClose={() => setOpened(false)}>
        <Stack>
          <Textarea label="What is wrong?" minRows={4} autosize data-autofocus />
          <Button onClick={() => setOpened(false)}>Send report</Button>
        </Stack>
      </Dialog>
    </>
  );
}
