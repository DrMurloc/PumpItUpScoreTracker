Object.assign(window.look, (() => {
  const { all, cut, shown, name } = window.look;
  const LOOKS = `display position min-width min-height margin-top margin-right margin-bottom margin-left padding-top padding-right padding-bottom
    padding-left border-top-width border-right-width border-bottom-width border-left-width border-top-color border-top-left-radius background-color
    background-image color font-family font-size font-weight font-style line-height letter-spacing text-transform text-align text-decoration-line
    white-space opacity overflow-x overflow-y box-shadow outline-style box-sizing appearance cursor list-style-type vertical-align flex-grow
    flex-shrink gap translate z-index visibility user-select`.split(/\s+/);

  const kindOf = element => {
    const kind = [];
    for (let up = element; up && kind.length < 4 && !up.matches('.page-body'); up = up.parentElement) kind.push(`${up.localName}.${up.getAttribute('class')}`);
    return kind.join(' ');
  };

  const beside = async styles => {
    const first = document.head.firstChild, sheets = [];
    document.head.insertAdjacentHTML('afterbegin', styles);
    await Promise.all(all('head > link[data-beside]').map(link => link.sheet || new Promise(done => { link.onload = done; })));
    for (let put = document.head.firstChild; put !== first; put = put.nextSibling) if (put.sheet) sheets.push(put.sheet);
    const wear = isOn => sheets.forEach(sheet => { sheet.disabled = !isOn; }), kinds = new Map();
    wear(false);
    for (const element of all('.page-body [class*="piu-"], .page-body [class*="piu-"] *')) {
      const kind = kindOf(element);
      if (!kinds.has(kind) && shown(element)) kinds.set(kind, element);
    }
    const lookOf = (element, style) => look => look.startsWith('margin') ? `${element.computedStyleMap().get(look)}` : style.getPropertyValue(look);
    const parts = [...kinds.values()], worn = () => parts.map(element => LOOKS.map(lookOf(element, getComputedStyle(element))));
    const without = worn();
    wear(true);
    const found = worn().flatMap((looks, i) => {
      const other = LOOKS.map((look, k) => [look, without[i][k], looks[k]]).filter(([, was, now]) => now !== was);
      return other.length ? [`beside MudBlazor ${other.slice(0, 4).map(([look, was, now]) => `its ${look} is ${cut(now, 60)} and not ${cut(was, 60)}`).join(', ')}: ${name(parts[i])}`] : [];
    });
    while (document.head.firstChild !== first) document.head.firstChild.remove();
    return { looked: parts.length, found };
  };

  return { beside };
})());
