import { PasswordInput, type PasswordInputProps } from '@mantine/core';

/**
 * Every field for a password. The one of Mantine does not mark the field when its value is wrong, so a screen reader would not say it, and
 * `Form` would not find the field to move the focus to it.
 */
export function PasswordField(props: PasswordInputProps) {
  return <PasswordInput aria-invalid={props.error ? true : undefined} {...props} />;
}
