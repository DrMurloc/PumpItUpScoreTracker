Object.assign(window.look, (() => {
  const { all, frames, put, shown, setAsideOtherMixes } = window.look;
  const NOT_A_PART = 'svg *, img, [data-instead], [data-counts-pictures]';

  const partOf = picture => picture.matches('.piu-titlebadge > .gem') ? picture.parentElement.querySelector('.name') ?? picture.nextElementSibling
    : picture.matches('.piu-tile > .art') ? picture.parentElement
    : picture.matches('.piu-chart > .cover > .art') ? picture.closest('.piu-chart').querySelector('.name')
    : picture.closest('.piu-face, .piu-monogram') ?? picture.nextElementSibling;
  const says = words => shown(words) && (words.matches('.piu-tile') ? getComputedStyle(words, '::before').content.includes(words.dataset.name)
    : words.textContent.trim() || words.ariaLabel || words.dataset.letter || words.dataset.letters || words.dataset.first);

  const placeOf = part => {
    if (!part.checkVisibility()) return null;
    const { x, y, width, height } = part.getBoundingClientRect();
    return [x, y + scrollY, width, height];
  };
  const say = place => place?.map(each => each.toFixed(1)).join(', ') ?? 'nowhere';
  const differs = (was, is) => !was !== !is || was?.some((each, side) => Math.abs(each - is[side]) > .1);

  const losePictures = async () => {
    put('*, *::before, *::after { transition: none !important; animation: none !important; content-visibility: visible !important }');
    while (document.querySelector('.live[aria-busy], [data-begins] .piu-picker:not(:has([role=option]))')) await frames(1);
    setAsideOtherMixes();
    const pictures = all('main img');
    for (const picture of pictures) picture.loading = 'eager';
    while (!pictures.every(picture => picture.complete && picture.naturalWidth)) await frames(1);
    await document.fonts.ready;
    await frames(1);
    const parts = all('main *').filter(part => !part.closest(NOT_A_PART)).map(part => [part, placeOf(part)]);

    const drawn = pictures.filter(picture => shown(picture) || shown(partOf(picture)));
    for (const picture of pictures) picture.src = 'data:,';
    while (!pictures.every(picture => 'lost' in picture.dataset && !picture.naturalWidth)) await frames(1);
    await frames(3);
    return {
      moved: parts.map(([part, was]) => [part, was, placeOf(part)]).filter(([, was, is]) => differs(was, is))
        .map(([part, was, is]) => `${part.cloneNode(false).outerHTML.slice(0, 90)} under ${part.closest('section')?.id ?? 'the top'}: was ${say(was)}, is ${say(is)}`),
      silent: drawn.filter(picture => shown(picture) || !says(partOf(picture)) && !picture.matches('.piu-art[data-kind=flag][alt=""]')).map(picture => picture.parentElement.outerHTML)
    };
  };

  return { losePictures };
})());
