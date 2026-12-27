import { type Category, categoryPictures } from './categories';
import classes from './category-picture.module.css';

interface Props {
  category: Category;
  /** `band` over the title of an activity, `tile` in a list. */
  shape: 'band' | 'tile';
}

/** The drawing of a category. It is decoration: the name of the category stands next to it as text. */
export function CategoryPicture({ category, shape }: Props) {
  return (
    <img className={classes.picture} data-shape={shape} src={categoryPictures[category]} alt="" />
  );
}
