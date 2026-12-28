import { Anchor, Button, Divider, SegmentedControl, Stack, Text } from '@mantine/core';
import { useState } from 'react';
import { Link } from 'react-router';
import { signInAddress, type SignInMethods } from '../../api/account';
import { useAppInfo } from '../../shared/app-info';
import { paths } from '../../shared/paths';
import classes from './account.module.css';
import { type AccountSource, PasswordForm } from './password-form';

const providerNames: Record<string, string> = {
  microsoft: 'Microsoft',
  google: 'Google',
  okta: 'Okta',
};

interface Props {
  methods: SignInMethods;
  /** Checked by `safePath`. */
  returnUrl: string;
}

/** The form for a name and a password, with a switch when there are two kinds of accounts, and a button for every other way. */
export function SignInMethodsView({ methods, returnUrl }: Props) {
  const { name } = useAppInfo();
  const { local, directory } = methods;
  const [picked, setPicked] = useState<AccountSource>('local');
  const source: AccountSource = local && directory ? picked : local ? 'local' : 'directory';
  const others = [
    ...(methods.windows ? [{ method: 'windows', label: 'Sign in with Windows' }] : []),
    ...methods.providers.map((method) => ({
      method,
      label: `Continue with ${providerNames[method] ?? method}`,
    })),
  ];

  return (
    <Stack>
      {local && directory && (
        <SegmentedControl
          fullWidth
          aria-label="Kind of account"
          value={picked}
          onChange={(value) => setPicked(value as AccountSource)}
          data={[
            { value: 'local', label: `${name} account` },
            { value: 'directory', label: 'Company account' },
          ]}
        />
      )}
      {(local || directory) && (
        // The key empties the form, so that the password of one account is not sent to the other place.
        <PasswordForm key={source} source={source} />
      )}
      {source === 'local' && methods.passwordResetByMail && (
        <Anchor component={Link} to={paths.forgotPassword} className={classes.link}>
          Forgot your password?
        </Anchor>
      )}
      {others.length > 0 && (local || directory) && <Divider label="or" />}
      {others.map(({ method, label }) => (
        // A normal link: the server sends the browser to the provider and back.
        <Button
          key={method}
          component="a"
          href={signInAddress(method, returnUrl)}
          variant="default"
          fullWidth
        >
          {label}
        </Button>
      ))}
      {!local && !directory && others.length === 0 && (
        <Text>No way to sign in is turned on. Ask the administrator of this server.</Text>
      )}
      {methods.registrationOpen && (
        <div className={classes.below}>
          <span>New here?</span>
          <Anchor component={Link} to={paths.register} className={classes.link}>
            Create an account
          </Anchor>
        </div>
      )}
    </Stack>
  );
}
