// With the ending, because the configuration of Vite reads this file too, and Node wants it.
import { paths } from './paths.ts';

/** The name until the server says another one. An administrator can change it on the settings page. */
export const defaultName = 'LetsMeet';

/** The page after signing in, and behind the logo. */
export const startPage = paths.activities;
