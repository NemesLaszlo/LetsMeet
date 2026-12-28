import { TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { useQueryClient } from '@tanstack/react-query';
import { AppError } from '../../api/app-error';
import { account } from '../../api/account';
import { Form } from '../../shared/form/form';
import { PasswordField } from '../../shared/form/password-field';
import {
  email,
  newPassword,
  newUserName,
  optional,
  required,
  rules,
  shortestPassword,
} from '../../shared/form/rules';
import { signInMethodsQuery, startSession } from '../../shared/session/session';
import { toasts } from '../../shared/toasts';

const tooLate = 'Somebody else has just created the administrator. Ask them for an account.';

/** Creates the first administrator of a new installation and signs in with it. */
export function SetupForm() {
  const client = useQueryClient();
  const form = useForm({
    initialValues: { userName: '', email: '', password: '', repeated: '' },
    validate: {
      userName: rules(required('Enter a user name.'), newUserName),
      email: optional(email),
      password: rules(required('Enter a password.'), newPassword),
      repeated: (value, { password }) =>
        value === password ? null : 'The passwords are not the same.',
    },
  });

  return (
    <Form
      form={form}
      submitLabel="Create administrator"
      fieldOfCode={{ UserNameTaken: 'userName' }}
      send={async ({ userName, email, password }) => {
        try {
          await account.setUp({ userName: userName.trim(), email: email.trim() || null, password });
        } catch (error) {
          const { setupOpen } = await client.fetchQuery({ ...signInMethodsQuery, staleTime: 0 });
          if (setupOpen) throw error;
          // The page shows the normal sign-in from here on, without this form.
          toasts.failed(new AppError('conflict', { message: tooLate }));
          return;
        }
        await startSession(client);
        void client.invalidateQueries(signInMethodsQuery);
      }}
    >
      <TextInput
        label="User name"
        autoComplete="username"
        autoCapitalize="none"
        spellCheck={false}
        {...form.getInputProps('userName')}
      />
      <TextInput
        label="Email (optional)"
        description="For a forgotten password"
        type="email"
        autoComplete="email"
        {...form.getInputProps('email')}
      />
      <PasswordField
        label="Password"
        description={`At least ${shortestPassword} characters`}
        autoComplete="new-password"
        {...form.getInputProps('password')}
      />
      <PasswordField
        label="Repeat the password"
        autoComplete="new-password"
        {...form.getInputProps('repeated')}
      />
    </Form>
  );
}
