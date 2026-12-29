const root = document.documentElement, now = () => location.pathname + location.search, MOVES = { duration: 300, easing: 'cubic-bezier(.2,.8,.2,1)' }, A_MINUTE = 60_000, ARRIVES_WITHIN = 400, MARKING = '?on=match';
let server, home, ends, shown = '', arrives = null, steps = Promise.resolve(), down = 0;
const ask = (what, ...with_) => server.invokeMethodAsync(what, ...with_), tell = (...all) => { ask(...all).catch(() => { }); };

const became = new Map();
const correct = at => {
  const was = now(), { state } = history; shown = at; if (was === at) return;
  if (state?.piuDialog) { for (const [old, is] of became) if (is === was) became.set(old, at); became.set(was, at); }
  history.replaceState(state?.piuDialog ? { ...state, piuDialog: new URL(at, location.href).href } : state, '', at);
};
const inTurn = step => { steps = steps.then(step).catch(() => { }); };
export const turn = at => inTurn(() => correct(at));
export const go = at => inTurn(() => { if (at === shown) return; became.delete(at); history[history.state?.piuDialog ? 'replaceState' : 'pushState']({ rzFrom: shown }, '', at); shown = at; });
export const leave = at => inTurn(async () => {
  const { rzFrom, piuDialog } = history.state ?? {}; if (at === shown) return;
  if (rzFrom === at) await new Promise(done => { arrives = done; setTimeout(done, ARRIVES_WITHIN); history.go(piuDialog ? -2 : -1); });
  arrives = null; correct(at);
});
const wentBack = () => {
  const to = now(); if (arrives) { arrives(); return true; } if (to === shown || !to.startsWith(shown.split(/[?]|\/Match\//)[0])) return false;
  if (became.get(to) === shown) { history.back(); return true; }
  shown = to; ask('Went', to).then(correct, () => { }); return true;
};

const list = () => home.querySelector('.rz-on'), lies = () => new Map(home.hidden ? [] : [...list()?.children ?? []].map(li => [li, [li.offsetLeft, li.offsetTop]]));
let lay = new Map();
const pops = (el, by) => { if (!PIU.calm()) el.animate([{ scale: 1 }, { scale: by, offset: .4 }, { scale: 1 }], { ...MOVES, duration: 460 }); };
const laid = seen => {
  const was = lay; lay = lies(); if (PIU.calm() || !was.size) return;
  for (const [li, [x, y]] of lay) { const before = was.get(li); if (!before) li.animate({ opacity: [0, 1] }, { ...MOVES, duration: 240 }); else if (before[0] !== x || before[1] !== y) li.animate({ translate: [`${before[0] - x}px ${before[1] - y}px`, '0 0'] }, MOVES); }
  for (const { target, attributeName } of seen) if (attributeName === 'data-fate' && target.dataset.fate) pops(target, 1.09);
};

export function open(page, dotnet, at) {
  [home, server, ends] = [page, dotnet, new AbortController()]; const on = (target, type, act, how = {}) => target.addEventListener(type, act, { signal: ends.signal, ...how });
  shown = now(); correct(at); PIU.onBack(wentBack); lay = lies();
  let stood = null; on(document, 'click', e => { const by = e.target.closest?.('.rz-names > button, .piu-listrow .acts > .piu-iconbtn'); if (by) stood = PIU.standing(by); }, { capture: true });
  const goOn = () => { if (!stood || stood.line.isConnected) return; const place = stood; stood = null; if (document.activeElement === document.body) PIU.goOn(place); };
  const seen = new MutationObserver(all => { laid(all); goOn(); }), sizes = new ResizeObserver(() => { lay = lies(); }); seen.observe(home, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-fate', 'hidden'] }); sizes.observe(home); on(ends.signal, 'abort', () => { seen.disconnect(); sizes.disconnect(); });

  let isDue = false, isTouched = false; const look = () => { if (!isDue || isTouched || document.hidden) return; isDue = false; ask('Look').then(address => inTurn(() => { correct(address); shell.setDockState(false, address.endsWith(MARKING)); }), () => { isDue = true; }); }, due = () => { isDue = true; look(); };
  const clock = setInterval(due, A_MINUTE); on(ends.signal, 'abort', () => clearInterval(clock)); on(document, 'visibilitychange', look); on(document, 'components-reconnect-state-changed', e => { if (e.detail?.state === 'hide') due(); }, { capture: true });
  for (const type of ['touchstart', 'touchend', 'touchcancel']) on(document, type, e => { isTouched = e.touches.length > 0; look(); }, { capture: true, passive: true });

  on(document, 'click', () => { const all = list(); if (all && all.dataset.large === undefined) down = scrollY; }, { capture: true });
  const isOver = () => document.querySelector('dialog[open], .mud-dialog, [popover]:popover-open:not([popover=manual])') !== null; let wasOver = false; on(document, 'keydown', () => { wasOver = isOver(); }, { capture: true });
  on(document, 'keydown', e => { if (e.key === 'Escape' && !e.defaultPrevented && !wasOver && !home.hidden) tell('Shut'); });
  on(document, 'openchanged', e => { if (e.target.id === 'rz-new' && e.detail.open && root.dataset.rz === 'desk') e.target.querySelector('input').focus(); });
  on(document, 'keydown', e => { if (e.key !== 'Enter' || e.isComposing || !e.target.matches('#rz-new input')) return; e.preventDefault(); if (root.dataset.rz === 'desk') document.querySelector('#rz-new .piu-listrow button')?.focus(); else e.target.blur(); });
}

export const opens = id => inTurn(() => { const window = document.getElementById(id); if (window && !window.open) window.showModal(); });
export function shows(name) {
  const row = [...home.querySelectorAll('[data-preset]')].find(each => each.dataset.preset === name); if (!row) return;
  row.scrollIntoView({ block: 'nearest', behavior: 'instant' }); pops(row, 1.03);
}
export const copies = text => navigator.clipboard.writeText(text).then(() => true, () => false);

export function rise() { scrollTo({ top: 0, behavior: 'instant' }); }
export function came(large, was) {
  scrollTo({ top: large ? 0 : down, behavior: 'instant' }); if (document.activeElement && document.activeElement !== document.body) return;
  home.querySelector(`.rz-one[data-match="${large ?? was}"] .rz-open`)?.focus({ preventScroll: true });
}

export function details(isOpen) { if (isOpen) PIU.lies(home, () => { PIU.liesNoMore(home); tell('CloseDetails'); }); else PIU.liesNoMore(home); }

export function shut() { ends?.abort(); PIU.onBack(null); }
