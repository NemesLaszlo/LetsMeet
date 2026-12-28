import { TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { useQueryClient } from '@tanstack/react-query';
import { account } from '../../api/account';
import { Form } from '../../shared/form/form';
import { PasswordField } from '../../shared/form/password-field';
import { required } from '../../shared/form/rules';
import { startSession } from '../../shared/session/session';

/** `local`: an account of the application. `directory`: one of the company. */
export type AccountSource = 'local' | 'directory';

export function PasswordForm({ source }: { source: AccountSource }) {
  const client = useQueryClient();
  const form = useForm({
    initialValues: { userName: '', password: '' },
    validate: {
      userName: required('Enter your user name.'),
      password: required('Enter your password.'),
    },
  });

  return (
    <Form
      form={form}
      submitLabel="Sign in"
      fieldOfCode={{ WrongPassword: 'password' }}
      send={async (credentials) => {
        await (source === 'local'
          ? account.signIn(credentials)
          : account.signInWithDirectory(credentials));
        await startSession(client);
      }}
    >
      <TextInput
        label={source === 'local' ? 'User name' : 'Company user name'}
        autoComplete="username"
        autoCapitalize="none"
        spellCheck={false}
        {...form.getInputProps('userName')}
      />
      <PasswordField
        label="Password"
        autoComplete="current-password"
        {...form.getInputProps('password')}
      />
    </Form>
  );
}
