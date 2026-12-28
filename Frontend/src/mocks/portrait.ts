const skins = ['#e8bd9d', '#c98f66', '#8f5d3f', '#f0cfb8', '#6f4630'];
const hairs = ['#2b2523', '#5a3c2b', '#8b6a45', '#3d3f45', '#a34f2c'];
const clothes = ['#182a73', '#147377', '#6b7785', '#4c62bd', '#0f595c'];
const cuts = [
  'M58 92C54 52 76 34 100 34S146 52 142 92C136 74 124 66 100 66S64 74 58 92Z',
  'M54 124C46 56 72 32 100 32S154 56 146 124H132C140 92 128 68 100 68S60 92 68 124Z',
  'M60 86C58 56 78 42 100 42S142 56 140 86C130 70 116 74 84 66C72 68 64 76 60 86Z',
];

/** A picture of an invented person: flat shapes without a face, always the same for one name. */
export function portrait(name: string): string {
  const seed = [...name].reduce((sum, letter) => (sum * 31 + letter.charCodeAt(0)) >>> 0, 7);
  const pick = (list: string[], shift: number) => list[(seed >>> shift) % list.length];
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200">
  <rect width="200" height="200" fill="#d5dbe3"/>
  <path d="M22 200C24 158 58 146 100 146S176 158 178 200Z" fill="${pick(clothes, 3)}"/>
  <path d="M84 112H116V150A16 16 0 0 1 84 150Z" fill="${pick(skins, 0)}"/>
  <ellipse cx="100" cy="90" rx="36" ry="42" fill="${pick(skins, 0)}"/>
  <path d="${pick(cuts, 5)}" fill="${pick(hairs, 2)}"/>
</svg>`;
}
