(() => {
  const LIST = '.piu-chartlist', at = el => el.getBoundingClientRect().top;
  const paneOf = el => { for (let pane = el.parentElement; pane; pane = pane.parentElement) if (/auto|scroll/.test(getComputedStyle(pane).overflowY) && pane.scrollHeight > pane.clientHeight) return pane; return document.scrollingElement; };
  const move = (pane, by) => pane.scrollBy({ top: by, behavior: 'instant' });

  const firstWhole = list => {
    const { left, width, top } = list.getBoundingClientRect(), x = left + Math.min(48, width / 2), hit = y => { const el = document.elementFromPoint(x, y); return el && list.contains(el) ? el : null; };
    if (top > 0 && hit(top + 2)) return null;
    for (let y = 2, edge = null; y < innerHeight; y += 12) { const el = hit(y); if (!el) continue; edge ??= y; const chart = el.closest('[data-chart]'); if (chart && at(chart) > edge - 12) return chart; }
    return null;
  };
  const places = new Map(), chartOf = ({ list, chart }) => list.querySelector(`[data-chart="${CSS.escape(chart)}"]`);
  const remember = () => {
    for (const list of document.querySelectorAll(LIST)) {
      const was = places.get(list), pane = paneOf(list), same = was && Math.abs(pane.scrollTop - was.scrolled) < 2 && chartOf(was), seen = same || firstWhole(list);
      if (seen) places.set(list, { list, pane, chart: seen.dataset.chart, top: at(seen), scrolled: pane.scrollTop, waits: true }); else places.delete(list);
    }
    for (const list of places.keys()) if (!list.isConnected) places.delete(list);
  };
  const keep = place => { const chart = chartOf(place); if (!chart) return; move(place.pane, at(chart) - place.top); place.scrolled = place.pane.scrollTop; };
  const grown = new ResizeObserver(all => requestAnimationFrame(() => all.forEach(({ target }) => { const place = places.get(target); if (place?.isKept) keep(place); })));
  const letGo = () => places.forEach(place => { place.isKept = false; grown.unobserve(place.list); });
  for (const type of ['wheel', 'touchmove', 'pointerdown', 'keydown']) document.addEventListener(type, letGo, { capture: true, passive: true });
  for (const type of ['click', 'change']) document.addEventListener(type, remember, true);
  document.addEventListener('scroll', () => places.forEach(place => { const chart = place.waits && !place.isKept && chartOf(place); if (chart) { place.top = at(chart); place.scrolled = place.pane.scrollTop; } }), { capture: true, passive: true });

  const turned = new MutationObserver(all => {
    for (const { target: list, attributeName } of all) {
      sayWhatHasNoRoom(); if (attributeName !== 'data-density') continue;
      const place = places.get(list); if (!PIU.calm()) list.animate([{ opacity: .3 }, { opacity: 1 }], { duration: 180, easing: 'ease-out' });
      if (!place) continue; place.waits = false; place.isKept = true; keep(place); grown.observe(list);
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
