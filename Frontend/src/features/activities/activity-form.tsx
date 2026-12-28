import { Button, Select, SimpleGrid, Skeleton, Text, Textarea, TextInput } from '@mantine/core';
import { DateTimePicker } from '@mantine/dates';
import { useForm } from '@mantine/form';
import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import type { ActivityCategory, SaveActivityDto } from '../../api/generated';
import { timeZonesListOptions } from '../../api/generated/@tanstack/react-query.gen';
import { readerZone, zoneName } from '../../shared/activity/time';
import { categories } from '../../shared/category/categories';
import { Form } from '../../shared/form/form';
import { maxLength, required, rules } from '../../shared/form/rules';
import { QueryView } from '../../shared/states/query-view';
import { describeStart, findZone, fromPicker, mistakeInStart, today, toPicker } from './start';

interface Props {
  /** What the activity is now. Without it, the form begins empty. */
  activity?: SaveActivityDto;
  submitLabel: string;
  save: (activity: SaveActivityDto) => Promise<unknown>;
  /** Where "Cancel" leads. */
  back: string;
}

/**
 * Plans an activity or changes it. The start is what the clocks of the place show, and the server makes a moment of it. It takes only the
 * time zones of its own list, so the form waits for that.
 */
export function ActivityForm(props: Props) {
  const zones = useQuery({ ...timeZonesListOptions(), staleTime: Infinity });
  return (
    <QueryView query={zones} loading={<Skeleton height={560} />}>
      {(list) => <Fields {...props} zones={list} />}
    </QueryView>
  );
}

function Fields({ activity, submitLabel, save, back, zones }: Props & { zones: string[] }) {
  const usualZone = activity?.timeZone ?? readerZone();
  const form = useForm({
    initialValues: {
      title: activity?.title ?? '',
      category: activity?.category ?? null,
      description: activity?.description ?? '',
      city: activity?.city ?? '',
      venue: activity?.venue ?? '',
      startsAtLocal: activity ? toPicker(activity.startsAtLocal) : null,
      timeZone: findZone(usualZone, zones),
    },
    validate: {
      title: rules(required('Give the activity a title.'), maxLength(100)),
      category: (value) => (value ? null : 'Choose a category.'),
      description: rules(required('Say what you are going to do.'), maxLength(4000)),
      city: rules(required('Enter the city.'), maxLength(100)),
      venue: rules(required('Enter where you meet.'), maxLength(200)),
      startsAtLocal: (value, { timeZone }) => mistakeInStart(value, timeZone),
      timeZone: (value) => (value ? null : 'Choose the time zone of the city where you meet.'),
    },
    transformValues: (values): SaveActivityDto => ({
      title: values.title.trim(),
      // What can be empty is not, or `validate` would have refused it.
      category: values.category!,
      description: values.description.trim(),
      city: values.city.trim(),
      venue: values.venue.trim(),
      startsAtLocal: fromPicker(values.startsAtLocal!),
      timeZone: values.timeZone!,
    }),
  });
  const { startsAtLocal, timeZone } = form.values;
  return (
    <Form
      form={form}
      submitLabel={submitLabel}
      send={save}
      fieldOfCode={{
        InvalidLocalTime: 'startsAtLocal',
        StartInPast: 'startsAtLocal',
        InvalidTimeZone: 'timeZone',
      }}
      actions={
        <Button component={Link} to={back} variant="default">
          Cancel
        </Button>
      }
    >
      <TextInput label="Title" maxLength={100} {...form.getInputProps('title')} />
      <Select
        label="Category"
        placeholder="Choose one"
        data={categories}
        {...form.getInputProps('category')}
        onChange={(value) => form.setFieldValue('category', value as ActivityCategory)}
      />
      <Textarea
        label="Description"
        description="What you are going to do, and what people should bring or know."
        autosize
        minRows={4}
        maxRows={14}
        {...form.getInputProps('description')}
      />
      <SimpleGrid cols={{ base: 1, sm: 2 }}>
        <TextInput label="City" autoComplete="off" {...form.getInputProps('city')} />
        <TextInput label="Meeting point" autoComplete="off" {...form.getInputProps('venue')} />
      </SimpleGrid>
      <SimpleGrid cols={{ base: 1, sm: 2 }}>
        <DateTimePicker
          label="Start"
          placeholder="Choose a day and a time"
          valueFormat="ddd, MMM D, YYYY h:mm A"
          defaultTimeValue="18:00"
          minDate={today(timeZone)}
          {...form.getInputProps('startsAtLocal')}
        />
        <Select
          label="Time zone"
          description={
            !findZone(usualZone, zones) &&
            `${zoneName(usualZone)} is not in the list of this server. Choose a zone whose clocks show the same.`
          }
          placeholder="Choose one"
          searchable
          nothingFoundMessage="No such time zone. Try the next large city."
          data={zones.map((zone) => ({ value: zone, label: zone.replaceAll('_', ' ') }))}
          {...form.getInputProps('timeZone')}
        />
      </SimpleGrid>
      <Text c="dimmed" role="status">
        {describeStart(startsAtLocal, timeZone, readerZone()) ??
          'The time is the one on the clocks of the city where you meet.'}
      </Text>
    </Form>
  );
}
