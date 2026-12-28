import type { AppLinksDto } from '../api/generated';
import { useAppInfo } from '../shared/app-info';
import classes from './footer.module.css';

const labels: [keyof AppLinksDto, string][] = [
  ['privacy', 'Privacy'],
  ['terms', 'Terms'],
  ['contact', 'Contact'],
];

/** The links that an administrator has set, below every page. Without any there is no footer. */
export function Footer() {
  const { links } = useAppInfo();
  const shown = labels.flatMap(([name, label]) => {
    const address = links[name];
    return address && isWebLink(address) ? [{ label, address }] : [];
  });
  if (shown.length === 0) return null;
  return (
    <footer className={classes.footer}>
      <ul className={classes.links}>
        {shown.map(({ label, address }) => (
          <li key={label}>
            <a href={address} className={classes.link}>
              {label}
            </a>
          </li>
        ))}
      </ul>
    </footer>
  );
}

/** The server checks this too. An address that starts with `javascript:` would run in the page of everybody who presses it. */
function isWebLink(address: string): boolean {
  return /^(https?:\/\/|mailto:)/i.test(address);
}
