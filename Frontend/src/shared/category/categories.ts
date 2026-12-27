import culture from '../../assets/categories/culture.svg';
import drinks from '../../assets/categories/drinks.svg';
import film from '../../assets/categories/film.svg';
import food from '../../assets/categories/food.svg';
import music from '../../assets/categories/music.svg';
import travel from '../../assets/categories/travel.svg';

/** The six kinds of activities, as the server names them. The generated client brings this type. */
export type Category = 'Culture' | 'Drinks' | 'Film' | 'Food' | 'Music' | 'Travel';

export const categoryPictures: Record<Category, string> = {
  Culture: culture,
  Drinks: drinks,
  Film: film,
  Food: food,
  Music: music,
  Travel: travel,
};

export const categories = Object.keys(categoryPictures) as Category[];
