import { Link } from 'react-router';
import logo from '../assets/logo.svg';
import { useAppInfo } from '../shared/app-info';
import { startPage } from '../shared/brand';
import classes from './brand-link.module.css';

/** Logo and name, which an administrator can change. It leads to the start page. */
export function BrandLink() {
  const info = useAppInfo();
  return (
    <Link to={startPage} className={classes.brand} aria-label={`${info.name}, start page`}>
      <img src={info.logo ?? logo} alt="" />
      <span>{info.name}</span>
    </Link>
  );
}
