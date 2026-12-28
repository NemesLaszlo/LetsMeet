import type { ActivityCategory } from '../../api/generated';
import culture from '../../assets/categories/culture.svg';
import drinks from '../../assets/categories/drinks.svg';
import film from '../../assets/categories/film.svg';
import food from '../../assets/categories/food.svg';
import music from '../../assets/categories/music.svg';
import travel from '../../assets/categories/travel.svg';

/** A category that the server gets one day has to get a drawing here, or this does not compile. */
export const categoryPictures: Record<ActivityCategory, string> = {
  Culture: culture,
  Drinks: drinks,
  Film: film,
  Food: food,
  Music: music,
  Travel: travel,
};

export const categories = Object.keys(categoryPictures) as ActivityCategory[];
