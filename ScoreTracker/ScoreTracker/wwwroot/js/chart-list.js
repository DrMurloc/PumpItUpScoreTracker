const FIRST = '[data-cl-first]', LIVE = '[data-cl-live]', CHART = '.piu-songcard .ball, .piu-chart .name, .piu-tile, .piu-chartrow .name, .cl-table th > a', CONTROLS = 'button, input', CAN_HAVE_THE_FOCUS = 'a[href], button, input', FIELD = 'input[type=search]', BAR = '.piu-mixbar';
const A_WORD = 4000, NEAR_THE_TOP = 160, TOPS = 'chart-list-tops', A_YEAR = 31536000;
const first = document.querySelector(FIRST), here = () => location.pathname + location.search, isHere = address => address.replace(/\?$/, '') === here(), calmly = top => scrollTo({ top, behavior: 'instant' });

const tops = (() => { try { return JSON.parse(sessionStorage.getItem(TOPS)) ?? {}; } catch { return {}; } })();
const step = () => history.state?.chartList ?? '', anew = () => ({ chartList: `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}` });
let height = scrollY; for (const what of ['scroll', 'click']) addEventListener(what, () => { height = scrollY; }, { capture: true, passive: true });
const leave = () => { tops[step()] = Math.round(height); try { sessionStorage.setItem(TOPS, JSON.stringify(tops)); } catch { } };
if (!step()) history.replaceState({ ...history.state, ...anew() }, '');

addEventListener('pointerdown', e => { if (e.target.closest?.(`${BAR} .strip`)) window.pageDock?.hold(true); });
for (const end of ['pointerup', 'pointercancel']) addEventListener(end, () => window.pageDock?.hold(false));

const showTheListOneIsOn = page => { const on = page.querySelector('.cl-tabs > [aria-current]'); if (on) on.parentElement.scrollLeft = on.offsetLeft - on.parentElement.offsetLeft - 16; };
showTheListOneIsOn(first ?? document);

let typed = 0, isLeft = false;
const isUnderADialog = () => history.state?.piuDialog !== undefined && document.querySelector('dialog:modal') !== null;
function write(address, isTyped) {
  const goesOn = isTyped && !history.state?.piuDialog && Date.now() - typed < A_WORD; typed = isTyped ? Date.now() : 0; if (isHere(address)) return;
  if (goesOn) { history.replaceState(history.state, '', address); return; }
  const isBelow = isUnderADialog(); if (!isLeft) leave();
  history.scrollRestoration = 'manual'; history[history.state?.piuDialog ? 'replaceState' : 'pushState'](anew(), '', address);
  if (isBelow) history.pushState({ ...history.state, piuDialog: location.href }, '');
}
addEventListener('pagehide', () => { history.scrollRestoration = 'auto'; });
if (history.scrollRestoration === 'manual') { calmly(tops[step()] ?? 0); history.scrollRestoration = 'auto'; }
if (first?.dataset.older !== undefined) history.replaceState(history.state, '', first.dataset.address);

const given = { press: -1, words: null, look: null }, placeIn = (list, what, el) => [...list.querySelectorAll(what)].indexOf(el);
first?.addEventListener('click', e => { const by = e.target.closest(CONTROLS); if (by && !by.matches(`${FIELD}, [popovertarget], ${BAR} *`)) given.press = placeIn(first, CONTROLS, by); });
first?.addEventListener('mixeslooked', e => { given.look = e.detail.to; });
first?.addEventListener('input', e => { if (e.target.matches(FIELD)) given.words = e.target.value; });
function takeOver(live) {
  const down = scrollY, was = document.activeElement, by = live.querySelectorAll(CAN_HAVE_THE_FOCUS)[placeIn(first, CAN_HAVE_THE_FOCUS, was)], field = live.querySelector(FIELD), marked = by && by === field ? [was.selectionStart, was.selectionEnd] : null;
  first.remove(); showTheListOneIsOn(live); if (scrollY !== down) calmly(down);
  if (given.words !== null) { field.value = given.words; field.dispatchEvent(new Event('input', { bubbles: true })); }
  if (by) { by.focus({ preventScroll: true }); if (marked) by.setSelectionRange(...marked); }
  if (given.press >= 0) live.querySelectorAll(CONTROLS)[given.press].click();
  const bar = live.querySelector(BAR); if (given.look !== null && bar) PIU.lights.pick(bar, given.look, { isResting: false }, 'mixeslooked');
}
if (first) PIU.arrives(LIVE, live => { if (first.isConnected) takeOver(live); });

export function start(live, server) {
  let waiting = 0;
  const correct = () => { const { address } = live.dataset; if (live.isConnected && !waiting && !history.state?.piuDialog && !isHere(address)) history.replaceState(history.state, '', address); };
  const ask = (what, ...given) => { waiting++; return server.invokeMethodAsync(what, ...given).finally(() => { waiting--; }).then(correct); };

  const wrote = () => write(live.dataset.address, live.dataset.writes.endsWith('typed'));
  const isFiltering = () => live.dataset.filtering !== undefined, leaveOnce = () => { if (isFiltering() && !isLeft) { leave(); isLeft = true; live.style.minHeight = `${live.offsetHeight}px`; } };
  new MutationObserver(seen => {
    leaveOnce();
    if (seen.some(each => each.attributeName === 'data-writes')) wrote(); else if (seen.some(each => each.attributeName === 'data-address')) correct();
    isLeft = isFiltering(); if (!isLeft) live.style.minHeight = '';
    if (!seen.some(each => each.attributeName === 'data-drawn')) return;
    const goes = live.dataset.drawn.split(' ')[1]; if (goes === 'page' || goes === 'top' && scrollY >= NEAR_THE_TOP) calmly(0); else if (goes === 'back') calmly(tops[step()] ?? 0);
  }).observe(live, { attributes: true, attributeFilter: ['data-writes', 'data-address', 'data-drawn', 'data-filtering'] });
  addEventListener('popstate', () => setTimeout(correct));
  leaveOnce(); if (live.dataset.writes) wrote();

  PIU.onBack(() => { typed = 0; live.querySelector(FIELD).blur(); ask('Went', here()); return true; });
  PIU.afterADrop(() => { if (live.isConnected && !live.closest('[data-offline]') && !live.querySelector(`${BAR}[data-by-hand]`)) ask('LeaveTheSlide'); });
  live.addEventListener('click', e => {
    const link = e.target.closest('a[href]'); if (!link || !PIU.isPlain(e) || link.closest('[data-offline], dialog')) return;
    if (link.matches(CHART)) { e.preventDefault(); const chart = link.closest('[data-chart]') ?? link.querySelector('[data-chart]'); server.invokeMethodAsync('Open', chart.dataset.chart, +live.dataset.list).then(isOpen => { if (!isOpen) location.assign(link.href); }); return; }
    const to = new URL(link.href); if (to.pathname !== new URL(live.dataset.address, location.href).pathname) return;
    e.preventDefault(); const address = to.pathname + (to.search || (link.href.endsWith('?') ? '?' : '')); if (isHere(address)) { calmly(0); return; } write(address); ask('GoTo', address);
  });

}

export function remember(name, value) { document.cookie = `${name}=${value}; path=/; max-age=${A_YEAR}; samesite=lax`; }
