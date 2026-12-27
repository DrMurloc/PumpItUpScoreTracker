export const PLAYED = 'Played', PASSES = 'Passes', PUMBILITY = 'Pumbility';

const MINUTE = 60, HOUR = 60 * MINUTE, DAY = 24 * HOUR, WEEK = 7 * DAY;

export const make = (tag, ...inside) => {
  const el = document.createElement(tag);
  el.append(...inside);
  return el;
};
export const filled = (words, ...given) => words.split(/(\{\d\})/).filter(Boolean).map(part => /^\{\d\}$/.test(part) ? given[+part[1]] : part);
export const inWords = (words, ...given) => filled(words, ...given).join('');
export const either = ([one, many], n) => n === 1 ? one : many;
export const atTheStart = words => words.charAt(0).toLocaleUpperCase() + words.slice(1);

export function inTheirWords(words) {
  const count = n => n.toLocaleString(words.culture, { useGrouping: true });
  const short = seconds => {
    const [size, unit] = seconds < HOUR ? [words.minutes, MINUTE] : seconds < DAY ? [words.hours, HOUR] : seconds < WEEK ? [words.days, DAY] : [words.weeks, WEEK];
    return seconds < MINUTE ? words.justNow : inWords(size, Math.floor(seconds / unit));
  };
  const back = seconds => seconds < MINUTE ? words.justNow : inWords(words.ago, short(seconds));
  const figure = (stat, { sum, gained }) => stat === PLAYED ? count(sum) : `+${gained || count(sum)}`;
  const formOf = (stat, { sum }) => sum === 1 ? words.stats[stat].one : words.stats[stat].many;
  const phrase = (stat, sums) => inWords(formOf(stat, sums), figure(stat, sums));
  const inBold = (stat, sums) => make('span', ...filled(formOf(stat, sums), make('b', figure(stat, sums))));
  const players = n => inWords(either(words.players, n), count(n));
  const passed = (isFirst, passes, upscores) => isFirst ? words.firstImport
    : [[words.newPasses, passes], [words.upscores, upscores]].filter(([, n]) => n).map(([forms, n]) => inWords(either(forms, n), count(n))).join(' · ');
  const faceFrom = (face, { name, picture }) => {
    face.removeAttribute('style');
    face.dataset.letter = [...name].find(letter => /[\p{L}\p{N}]/u.test(letter))?.toUpperCase() ?? '?';
    face.setAttribute('aria-label', name);
    face.append(Object.assign(new Image(), { alt: '', src: picture }));
    return face;
  };
  return { back, count, faceFrom, figure, formOf, inBold, passed, phrase, players, short };
}
