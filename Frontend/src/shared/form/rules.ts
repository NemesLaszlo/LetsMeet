/** Checks of single fields. They repeat the limits of the server, so that a mistake shows before anything is sent. */
export type Rule = (value: string) => string | null;

/** The lengths of a password in the account library, which has no rules about digits or capital letters. */
export const shortestPassword = 10;
const longestPassword = 200;

/** The first text of these rules that is not null. */
export function rules(...all: Rule[]): Rule {
  return (value) => {
    for (const rule of all) {
      const text = rule(value);
      if (text) return text;
    }
    return null;
  };
}

/** Checks a field that may stay empty. */
export const optional =
  (rule: Rule): Rule =>
  (value) =>
    value.trim() ? rule(value) : null;

export const required =
  (text: string): Rule =>
  (value) =>
    value.trim() ? null : text;

export const maxLength =
  (length: number): Rule =>
  (value) =>
    value.trim().length > length ? `Use at most ${length} characters.` : null;

/** A user name for a new account: letters and digits of every language, dots, underscores and hyphens. */
export const newUserName: Rule = (value) =>
  /^[\p{L}\p{M}\p{N}._-]{3,40}$/u.test(value.trim())
    ? null
    : 'Use 3 to 40 letters, digits, dots, underscores or hyphens.';

export const newPassword: Rule = (value) => {
  if (value.length < shortestPassword) return `Use at least ${shortestPassword} characters.`;
  if (value.length > longestPassword) return `Use at most ${longestPassword} characters.`;
  return null;
};

export const email: Rule = (value) =>
  /^[^\s@<>()[\],;:\\"]+@[^\s@<>()[\],;:\\"]+$/.test(value.trim())
    ? null
    : 'Enter an email address, like ana@example.com.';
