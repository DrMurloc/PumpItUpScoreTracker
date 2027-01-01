(() => {
  const LIST = '.piu-chartlist', WAITS = 10000, box = el => el.getBoundingClientRect(), at = el => box(el).top;
  const paneOf = el => { for (let pane = el.parentElement; pane; pane = pane.parentElement) if (/auto|scroll/.test(getComputedStyle(pane).overflowY) && pane.scrollHeight > pane.clientHeight) return pane; return document.scrollingElement; };
  const move = (pane, by) => pane.scrollBy({ top: by, behavior: 'instant' });

  const edgeOf = ({ list, pane }) => {
    const { left, width, top } = box(list), x = left + Math.min(48, width / 2); let y = Math.max(0, top, pane === document.scrollingElement ? 0 : at(pane)) + 2;
    while (y < innerHeight) { const el = document.elementFromPoint(x, y); if (!el) return null; if (list.contains(el)) return top > y - 3 ? null : y; y = Math.max(y + 12, box(el).bottom + 2); }
    return null;
  };
  const firstWhole = place => {
    const { list } = place, { top, bottom, width } = box(list); if (!width || bottom < 0 || top > innerHeight) return null;
    place.edge ??= edgeOf(place); if (place.edge === null || top > place.edge - 3) return null;
    const charts = place.charts ??= [...list.querySelectorAll('[data-chart]')].filter(chart => chart.checkVisibility()); let from = 0, to = charts.length;
    while (from < to) { const half = from + to >> 1; if (at(charts[half]) > place.edge - 12) to = half; else from = half + 1; }
    return charts[from] && at(charts[from]) < innerHeight ? charts[from] : null;
  };
  const chartOf = ({ list, el }) => {
    if (!el || el.isConnected) return el; const { chart, twin } = el.dataset, same = `[data-chart="${CSS.escape(chart)}"]`, seen = what => [...list.querySelectorAll(what)].find(each => each.checkVisibility());
    return seen(same + (twin ? `[data-twin="${twin}"]` : ':not([data-twin])')) ?? seen(same);
  };
  const places = new Map(), stand = (place, el) => { place.el = el; place.top = el && at(el); };
  const remember = () => {
    for (const list of places.keys()) if (!list.isConnected) places.delete(list);
    for (const list of document.querySelectorAll(LIST)) {
      const was = places.get(list), kept = was?.keptAt !== undefined && chartOf(was), isStill = kept && Math.abs(at(kept) - was.keptAt) < 2;
      const place = { list, pane: paneOf(list), until: performance.now() + WAITS, keptAt: isStill ? was.keptAt : undefined }; stand(place, isStill ? kept : firstWhole(place)); places.set(list, place);
    }
  };
  const keep = place => { const chart = chartOf(place); if (!chart) return; move(place.pane, at(chart) - place.top); place.el = chart; place.keptAt = at(chart); };
  const grown = new ResizeObserver(all => requestAnimationFrame(() => all.forEach(({ target }) => { const place = places.get(target); if (place?.isKept) keep(place); })));
  const letGo = () => places.forEach(place => { place.isKept = false; grown.unobserve(place.list); });
  for (const type of ['wheel', 'touchmove', 'pointerdown', 'keydown']) document.addEventListener(type, letGo, { capture: true, passive: true });
  for (const type of ['click', 'change']) document.addEventListener(type, remember, true);
  document.addEventListener('scroll', () => { const now = performance.now(); places.forEach(place => {
    if (place.isKept) return; if (place.until < now) { places.delete(place.list); return; }
    place.keptAt = undefined; stand(place, firstWhole(place));
  }); }, { capture: true, passive: true });

  const turned = new MutationObserver(all => {
    for (const { target: list, attributeName } of all) {
      sayWhatHasNoRoom(); if (attributeName !== 'data-density') continue;
      const place = places.get(list); if (!PIU.calm()) list.animate([{ opacity: .3 }, { opacity: 1 }], { duration: 180, easing: 'ease-out' });
      if (!place) continue; Object.assign(place, { until: 0, isKept: true, charts: null }); keep(place); grown.observe(list);
    }
  });
  PIU.arrives(LIST, list => turned.observe(list, { attributes: true, attributeFilter: ['data-density', 'style'] }));

  const STUCK = '.piu-band[data-sticks]';
  document.addEventListener('scroll', () => { for (const band of document.querySelectorAll(STUCK)) band.toggleAttribute('data-stuck', at(band.firstElementChild) - at(band) > 1); }, { capture: true, passive: true });
  document.addEventListener('click', e => {
    const name = e.target.closest?.(`${STUCK} > summary`), above = name?.parentElement.open ? at(name) - at(name.parentElement) : 0;
    if (above > 1) move(paneOf(name), -above);
  });

  const PICKER = '.piu-columnpicker', OPEN = `${PICKER} > :popover-open`, ticked = picker => [...picker.querySelectorAll('[data-column]')].filter(box => box.querySelector('input').checked).map(box => box.dataset.column);
  const sayWhatHasNoRoom = () => {
    const box = document.querySelector(OPEN); if (!box) return;
    const list = [...document.querySelectorAll(`${LIST}[data-density=table]`)].find(each => box.compareDocumentPosition(each) & Node.DOCUMENT_POSITION_FOLLOWING), says = box.querySelector('[data-says]');
    const gone = [...list?.querySelectorAll('.heads > [data-column]') ?? []].filter(head => head.getBoundingClientRect().width < 1).map(head => head.dataset.column), lang = document.documentElement.lang || 'en';
    const names = gone.length > 3 ? [...gone.slice(0, 2), says.dataset.more.replace('{0}', gone.length - 2)] : gone, words = gone.length ? says.dataset.says.replace('{0}', new Intl.ListFormat(lang).format(names)) : '';
    if (says.textContent !== words) says.textContent = words;
  };
  document.addEventListener('toggle', e => { if (e.newState === 'open' && e.target.matches?.(OPEN)) sayWhatHasNoRoom(); }, true);
  addEventListener('resize', () => requestAnimationFrame(sayWhatHasNoRoom));
  PIU.arrives(`${PICKER}[data-remember]`, picker => {
    const was = PIU.kept(picker.dataset.remember); if (was === null) return; const on = new Set(JSON.parse(was));
    for (const box of picker.querySelectorAll('[data-column] input')) if (box.checked !== on.has(box.closest('[data-column]').dataset.column)) { box.checked = !box.checked; box.dispatchEvent(new Event('change', { bubbles: true })); }
  });
  document.addEventListener('change', e => { const picker = e.isTrusted && e.target.closest?.(`${PICKER}[data-remember]`); if (picker) PIU.keep(picker.dataset.remember, JSON.stringify(ticked(picker))); });
})();
