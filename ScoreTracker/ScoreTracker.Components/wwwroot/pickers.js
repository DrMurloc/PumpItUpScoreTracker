(() => {
  const RANGE = '.piu-range', TRACK = `${RANGE} > .track`, SIDEWAYS = 6, NEAR = 10, $ = (what, within) => within.querySelector(what), $$ = (what, within) => [...within.querySelectorAll(what)];
  const partsOf = range => {
    const track = $(':scope > .track', range), from = $('[data-thumb=from]', track), to = $('[data-thumb=to], [data-thumb=value]', track), min = +to.min, max = +to.max, step = +to.step || 1, hasBubbles = range.dataset.bubbles !== undefined;
    const across = max - min + (from || hasBubbles ? step : 0) || 1, before = thumb => hasBubbles ? step / 2 : thumb === to && from ? step : 0;
    return { range, track, from, to, min, max, step, hasBubbles, across, before, placeOf: thumb => (+thumb.value - min + before(thumb)) / across };
  };
  const say = (node, words) => { if (node.firstChild) node.firstChild.nodeValue = words; };
  const paint = (range, moved) => {
    const { track, from, to, min, max, step, placeOf } = partsOf(range), { words, sentences, any } = range.dataset;
    if (from && +from.value > +to.value) { if (moved === from) from.value = to.value; else to.value = from.value; }
    const all = words ? JSON.parse(words) : null, [both, only, up, down] = JSON.parse(sentences), low = from ? +from.value : min, high = +to.value;
    const written = value => all ? all[Math.round((value - min) / step)] : value.toLocaleString(range.closest('[lang]')?.lang || 'en', { useGrouping: 'always', maximumFractionDigits: 3 }), put = (sentence, ...values) => values.reduce((text, value, at) => text.replace(`{${at}}`, () => written(value)), sentence);
    track.style.setProperty('--a', from ? placeOf(from).toFixed(5) : 0); track.style.setProperty('--b', placeOf(to).toFixed(5)); if (held?.track !== track) track.toggleAttribute('data-one', !!from && low === high);
    say($(':scope > output', range), any && low === min && high === max ? any : !from ? written(high) : low === high ? put(only, low) : any && high === max ? put(up, low) : any && low === min ? put(down, high) : put(both, low, high));
    for (const thumb of [from, to]) if (thumb) { thumb.setAttribute('aria-valuetext', written(+thumb.value)); $$('[data-of]', thumb.nextElementSibling).forEach(bubble => { bubble.hidden = +bubble.dataset.of !== +thumb.value; }); }
    $$('.hist > i', range).forEach((bar, at, bars) => { const value = bars.length > 1 ? min + (max - min) * at / (bars.length - 1) : min; bar.toggleAttribute('data-in', value > low - step / 2 && value < high + step / 2); });
  };
  const tell = (thumb, ...types) => { for (const type of types) thumb.dispatchEvent(new Event(type, { bubbles: true })); };

  let held = null;
  const grab = e => {
    const parts = partsOf(held.range), { track, from, to, min, step, across, placeOf } = parts, box = track.getBoundingClientRect(), half = $('.hand', track).offsetWidth / (from && !parts.hasBubbles ? 1 : 2), left = box.left + half, wide = box.width - 2 * half, at = (held.x - left) / wide;
    const thumb = from && at < (placeOf(from) + placeOf(to)) / 2 ? from : to, isNear = Math.abs(at - placeOf(thumb)) * wide < half + NEAR;
    Object.assign(held, parts, { isOn: true, thumb, left, wide, was: thumb.value, grip: isNear ? at - placeOf(thumb) : 0 }); track.dataset.held = '';
    if (!isNear) { thumb.value = min + Math[from || parts.hasBubbles ? 'floor' : 'round'](at * across / step) * step; tell(thumb, 'input'); }
    track.setPointerCapture(e.pointerId); thumb.focus({ preventScroll: true });
  };
  const pull = e => {
    const { track, thumb, from, to, min, max, step, across, before, left, wide, grip } = held, place = value => (value - min + before(thumb)) / across, was = thumb.value; thumb.dataset.lit = '';
    const at = Math.max(place(thumb === to && from ? +from.value : min), Math.min((e.clientX - left) / wide - grip, place(thumb === from ? +to.value : max)));
    thumb.value = min + Math.round((at * across - before(thumb)) / step) * step; if (thumb.value !== was) tell(thumb, 'input');
    track.style.setProperty(thumb === from ? '--a' : '--b', at.toFixed(5));
  };
  const drop = (e, isKept) => {
    if (held?.finger !== e.pointerId) return; if (!held.isOn) { if (!isKept) { held = null; return; } grab(e); }
    const { track, range, thumb, was } = held; held = null; delete track.dataset.held; delete thumb.dataset.lit; if (!isKept) thumb.value = was;
    if (thumb.value !== was) { paint(range, thumb); tell(thumb, 'change'); } else if (range.dataset.picks === undefined) paint(range, thumb); else PIU.settle(range);
  };

  document.addEventListener('input', e => { const range = e.target.type === 'range' && e.target.closest(RANGE); if (range) paint(range, e.target); });
  document.addEventListener('pointerdown', e => {
    const track = e.target.closest?.(TRACK); if (!track || e.button || held?.track.isConnected && held.finger !== e.pointerId || $('input:disabled, [data-waits]', track)) return;
    held = { track, range: track.parentElement, x: e.clientX, y: e.clientY, finger: e.pointerId }; if (e.pointerType === 'mouse') { e.preventDefault(); grab(e); }
  });
  document.addEventListener('pointermove', e => { if (held?.finger !== e.pointerId) return; const far = Math.abs(e.clientX - held.x); if (!held.isOn && (far < SIDEWAYS || far < Math.abs(e.clientY - held.y))) return; if (!held.isOn) grab(e); pull(e); });
  document.addEventListener('pointerup', e => drop(e, true));
  document.addEventListener('pointercancel', e => drop(e, false));
  document.addEventListener('keydown', e => {
    const by = { PageUp: 10, PageDown: -10 }[e.key], thumb = by && e.target.matches?.(`${RANGE} input`) && e.target; if (!thumb || thumb.dataset.waits !== undefined) return;
    e.preventDefault(); const was = thumb.value; thumb.value = +was + by * (+thumb.step || 1); if (thumb.value !== was) tell(thumb, 'input', 'change');
  });
  PIU.arrives(RANGE, range => { range.dataset.scripted = ''; });
  PIU.paint = paint;
})();
(() => {
  const MENU = '.piu-mix > .mixes', ROW = '[role=menuitemradio]', all = (what, within) => [...within.querySelectorAll(what)];
  const paintMix = list => {
    const picker = list.parentElement, menu = picker.querySelector(':scope > .mixes'), face = picker.querySelector(':scope > :is(.open, .pill)'), rows = all(ROW, menu), on = rows.find(row => row.dataset.mixIs === list.value), name = face.querySelector('.name');
    for (const row of rows) row.setAttribute('aria-checked', String(row === on)); picker.dataset.is = list.value;
    all('.logo[data-of]', face).forEach(logo => { logo.hidden = logo.dataset.of !== on?.dataset.logo; }); name.firstChild.nodeValue = on ? on.querySelector('.words > b').textContent : name.dataset.none;
  };
  const unfold = (menu, isOpen) => {
    const more = menu.querySelector(':scope > [data-more]'); if (!more) return; more.setAttribute('aria-expanded', String(isOpen));
    all(':scope > .old', menu).forEach(row => { row.hidden = !isOpen; if (row.matches('button')) row.disabled = !isOpen; });
  };
  document.addEventListener('click', e => {
    const more = e.target.closest?.(`${MENU} > [data-more]`); if (!more) return; e.preventDefault(); e.stopPropagation();
    const isOpen = more.getAttribute('aria-expanded') !== 'true'; unfold(more.parentElement, isOpen); if (isOpen) more.scrollIntoView({ block: 'start', behavior: PIU.calm() ? 'instant' : 'smooth' });
  }, true);
  document.addEventListener('click', e => {
    const row = e.target.closest?.(`${MENU} > ${ROW}`), list = row?.closest('.piu-mix').querySelector(':scope > select'); if (!row || row.getAttribute('aria-disabled') === 'true' || list.value === row.dataset.mixIs) return;
    list.value = row.dataset.mixIs; list.dispatchEvent(new Event('change', { bubbles: true }));
  });
  document.addEventListener('beforetoggle', e => { if (e.newState === 'open' && e.target.matches?.(MENU)) unfold(e.target, e.target.querySelector(':scope > .old[aria-checked=true]') !== null); }, true);
  document.addEventListener('toggle', e => { if (e.newState === 'open' && e.target.matches?.(MENU)) e.target.querySelector(':scope > [aria-checked=true]')?.scrollIntoView({ block: 'nearest' }); }, true);
  PIU.paintMix = paintMix;
})();
