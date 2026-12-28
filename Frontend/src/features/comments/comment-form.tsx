import { Text, Textarea } from '@mantine/core';
import { useForm } from '@mantine/form';
import { type KeyboardEvent, useEffect, useRef } from 'react';
import { type CommentDto, commentsCreate, type CreateCommentDto } from '../../api/generated';
import { Form } from '../../shared/form/form';
import { maxLength, required, rules } from '../../shared/form/rules';
import { newId } from '../../shared/new-id';
import classes from './comments.module.css';

interface Props {
  activityId: string;
  onSent: (comment: CommentDto) => void;
}

/** Writes a comment. It works also while the connection for the messages is lost. */
export function CommentForm({ activityId, onSent }: Props) {
  /** What was sent and not answered. */
  const unanswered = useRef<CreateCommentDto>(null);
  const field = useRef<HTMLTextAreaElement>(null);
  const form = useForm({
    initialValues: { body: '' },
    validate: { body: rules(required('Write something first.'), maxLength(1000)) },
  });

  useEffect(() => {
    // The keyboard of a phone covers the lower half when it opens. The browser keeps the field above it, but not the button.
    const { visualViewport } = window;
    const showAll = () => {
      if (document.activeElement !== field.current) return;
      field.current?.form?.scrollIntoView({ block: 'nearest' });
    };
    visualViewport?.addEventListener('resize', showAll);
    return () => visualViewport?.removeEventListener('resize', showAll);
  }, []);

  async function send(values: { body: string }): Promise<void> {
    const body = values.body.trim();
    // The answer can get lost although the comment is stored. With the same id it is not stored twice. Another text is another comment.
    if (unanswered.current?.body !== body) unanswered.current = { id: newId(), body };
    const { data } = await commentsCreate({
      path: { id: activityId },
      body: unanswered.current,
    });
    unanswered.current = null;
    form.reset();
    onSent(data);
  }

  return (
    <Form
      form={form}
      submitLabel="Send"
      send={send}
      actions={
        <Text size="sm" c="dimmed" className={classes.hint}>
          Enter sends, Shift and Enter make a new line.
        </Text>
      }
    >
      <Textarea
        ref={field}
        label="Write a comment"
        autosize
        minRows={2}
        maxRows={8}
        enterKeyHint="send"
        onKeyDown={sendWithEnter}
        {...form.getInputProps('body')}
      />
    </Form>
  );
}

function sendWithEnter(event: KeyboardEvent<HTMLTextAreaElement>): void {
  // In Japanese and other languages, Enter also takes a word that is suggested while typing.
  if (event.key !== 'Enter' || event.shiftKey || event.nativeEvent.isComposing) return;
  event.preventDefault();
  event.currentTarget.form?.requestSubmit();
}
