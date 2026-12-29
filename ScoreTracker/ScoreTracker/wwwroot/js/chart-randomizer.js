const root = document.documentElement, em = () => parseFloat(getComputedStyle(root).fontSize), finger = matchMedia('(pointer: coarse)');
const under = selector => { const el = document.querySelector(selector); return el?.checkVisibility() ? el.getBoundingClientRect().bottom : 0; };
const pages = new WeakMap();

const DOCK = 'dock', SIDE = 'side', DESK = 'desk';
const stands = () => root.dataset.rz;
function measure() {
  const by = em(), wide = innerWidth / by, high = innerHeight / by, upright = finger.matches && high > wide * .9;
  root.dataset.rz = wide > high && high <= 30 && wide >= 38 ? SIDE : wide < 60 || upright ? DOCK : DESK;
  root.toggleAttribute('data-rz-tight', stands() === DOCK && high < 30);
  root.toggleAttribute('data-rz-inline', stands() === DOCK && wide >= 43);
}

const FITS = { desk: { least: 10, from: 1, over: [15.25, 15.25] }, beside: { least: 8, large: 11.5, over: [18.5, 15.25] }, phone: { least: 6.25, from: 2, over: [18.5, 15.25] }, side: { least: 8, large: 11.5, over: [9, 9] } }, LARGE = 18.75, LINE = 3.125, BESIDE = 37.5, GAP = .625, SHAPE = 9 / 16;
const fitting = () => FITS[stands() === DOCK ? innerWidth / em() >= BESIDE ? 'beside' : 'phone' : stands()];
function fill(cards, places, high, largest = LARGE, fewest = null) {
  const by = em(), room = cards.clientWidth, { least, large, from = Math.ceil((room / by + GAP) / (large + GAP)) } = { ...fitting(), ...fewest };
  const gap = GAP * by, most = Math.max(1, Math.floor((room + gap) / (least * by + gap)));
  const wide = across => Math.min(largest * by, (room - (across - 1) * gap) / across), fits = across => Math.ceil(places / across) * (wide(across) * SHAPE + gap) - gap <= high;
  let across = most; while (across > from && fits(across - 1)) across--; while (across < most && across < places && wide(across + 1) > wide(across) - 1) across++;
  cards.style.setProperty('--across', across); cards.style.setProperty('--card', `${wide(across) - .02}px`);
}
function sizeCards({ home, cards, line }) {
  const places = line.childElementCount, rows = +home.dataset.rzRows; if (!cards.clientWidth || !places) return;
  fill(cards, places, root.clientHeight - (fitting().over[rows ? 1 : 0] + rows * LINE) * em());
}

const PICTURE = 3.625, PLAIN = 1.125;
function sizeDraw({ home }) {
  const draw = home.querySelector('.rz-draw'), room = draw.clientWidth; if (!room) return; const by = em(), pen = sizeDraw.pen ??= document.createElement('canvas').getContext('2d'), label = draw.querySelector('.label'), { font, letterSpacing } = getComputedStyle(label);
  pen.font = font; const wide = words => pen.measureText(words).width + words.length * (parseFloat(letterSpacing) || 0), [whole, short] = ['.whole', '.short'].map(what => wide(label.querySelector(what).textContent)), beside = room - PICTURE * by, alone = room - PLAIN * by;
  draw.toggleAttribute('data-short', whole > alone); draw.toggleAttribute('data-plain', whole > beside && whole <= alone || short > beside);
}

const glide = (page, left, ms = 280) => {
  const ends = performance.now() + (PIU.calm() ? 0 : ms); let last = performance.now(); cancelAnimationFrame(page.gliding);
  const step = t => {
    const by = left(), share = Math.min(1, Math.max(16, t - last) / Math.max(16, ends - t)); if (by === null) return; last = t;
    if (Math.abs(by) >= 1) { page.ownScroll = performance.now() + 150; scrollBy({ top: by * share, behavior: 'instant' }); }
    if (t < ends) page.gliding = requestAnimationFrame(step);
  };
  page.gliding = requestAnimationFrame(step);
};
const deckOf = page => page.home.querySelector('.rz-deck').getBoundingClientRect();
const bring = page => {
  if (stands() !== DOCK || page.home.dataset.form !== 'whole') return;
  glide(page, () => {
    const row = page.home.querySelector('.rz-bucket[data-rz-lit], .rz-few'); if (!row || root.dataset.filtering !== undefined) return null;
    const { top, bottom } = row.getBoundingClientRect(), high = under('.shell-appbar, header') + 8, low = bottom + 8 - deckOf(page).top; return top < high ? top - high : low > 0 ? Math.min(low, top - high) : 0;
  });
};

const cardsIn = line => [...line.querySelectorAll(':scope > [data-card]')], spots = line => new Map([...line.children].map(li => [li, [li.offsetLeft, li.offsetTop]]));
const MOVES = { duration: 220, easing: 'cubic-bezier(.2,.8,.2,1)' };
function glideCards(page, was) {
  if (PIU.calm() || page.look !== page.home.dataset.rzLook || page.wide !== page.cards.clientWidth) return;
  for (const [li, [x, y]] of was) { const dx = x - li.offsetLeft, dy = y - li.offsetTop; if (li.isConnected && li !== page.carry?.li && (dx || dy)) li.animate({ translate: [`${dx}px ${dy}px`, '0 0'] }, MOVES); }
}
const TURNS = 600;
const settled = page => { page.spots = spots(page.line); page.look = page.home.dataset.rzLook; page.wide = page.cards.clientWidth; };
const goOnInTheSamePlace = page => {
  if (page.held === undefined || page.held.li.isConnected || document.activeElement !== document.body && document.activeElement !== null) return;
  const next = page.line.children[Math.min(page.held.at, page.line.childElementCount - 1)], to = next?.querySelector('.dots button') ?? next?.querySelector('button, a'), until = performance.now() + TURNS; page.held = undefined; page.wants = to;
  const go = () => { if (!to?.isConnected || page.wants !== to) return; to.focus({ preventScroll: true }); if (document.activeElement !== to && performance.now() < until) requestAnimationFrame(go); else page.wants = null; }; go();
};
const goOnAtDraw = ({ home }) => { const on = document.activeElement; if (on?.closest('.rz-board') && !on.closest('.piu-filterfield') && (!on.checkVisibility() || home.dataset.rzFolded !== undefined && on.closest('.rz-map .field'))) home.querySelector('.rz-draw button').focus({ preventScroll: true }); };
function laid(page) {
  const { line } = page, was = page.spots; for (const li of line.children) li.style.order = ''; page.dropped?.(); page.dropped = null;
  sizeCards(page); glideCards(page, was); settled(page); goOnInTheSamePlace(page);
}

const HOLD = 330, SLOP = 6, FALLS_BACK = 4000;
const place = (page, x, y) => {
  const { line, carry } = page, { left, top, bottom } = line.getBoundingClientRect(); if (y < top - 40 || y > bottom + 40) return carry.place;
  const mates = carry.order.filter(li => li !== carry.li && li.dataset.card !== undefined), at = mates.findIndex(li => { const high = top + li.offsetTop, low = high + li.offsetHeight; return y < high || y < low && x < left + li.offsetLeft + li.offsetWidth / 2; });
  return at < 0 ? mates.length : at;
};
const makeRoom = (page, at) => {
  const { carry, line } = page, cards = cardsIn(line), rest = cards.filter(li => li !== carry.li), lying = [...line.children], goes = [...rest.slice(0, at), carry.li, ...rest.slice(at)]; let next = 0;
  carry.order = lying.map(li => li.dataset.card === undefined ? li : goes[next++]); const was = spots(line); carry.order.forEach((li, i) => { li.style.order = i; }); carry.place = at; glideCards(page, was);
};
function lift(page) {
  const { carry } = page, { li, x, y } = carry, { left, top, width, height } = li.getBoundingClientRect(), ghost = li.cloneNode(true); ghost.classList.add('rz-ghost');
  for (const name of ['data-card', 'data-turns', 'data-stepped', 'id']) ghost.removeAttribute(name); Object.assign(ghost.style, { width: `${width}px`, height: `${height}px` }); const box = Object.assign(document.createElement('div'), { className: 'piu-page' }); box.style.display = 'contents'; box.append(ghost); document.body.append(box);
  const home = cardsIn(page.line).indexOf(li); Object.assign(carry, { live: true, ghost, box, dx: x - left, dy: y - top, home, place: home, order: [...page.line.children] }); li.dataset.gap = ''; root.dataset.rzCarrying = '';
  if (page.home.dataset.form === 'whole' && stands() === DOCK) page.tell('Close'); if (navigator.userActivation?.hasBeenActive) navigator.vibrate?.(10); try { page.line.setPointerCapture(carry.pointer); } catch { }
  carryTo(page, x, y); requestAnimationFrame(() => creep(page));
}
function carryTo(page, x, y) { const { carry } = page; Object.assign(carry, { x, y }); carry.ghost.style.translate = `${x - carry.dx}px ${y - carry.dy}px`; const at = place(page, x, y); if (at !== carry.place) makeRoom(page, at); }
function creep(page) {
  const { carry } = page; if (!carry?.live) return; const low = stands() === DOCK ? deckOf(page).top : innerHeight, high = under('.shell-appbar, header'), by = carry.y < high + 48 ? -7 : carry.y > low - 48 ? 7 : 0;
  if (by) { scrollBy({ top: by, behavior: 'instant' }); carryTo(page, carry.x, carry.y); } requestAnimationFrame(() => creep(page));
}
function letGo(page, keeps) {
  const { carry } = page; page.carry = null; clearTimeout(carry?.timer); if (!carry?.live) return; carry.box.remove(); delete root.dataset.rzCarrying;
  const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); }; addEventListener('click', stop, { capture: true, once: true }); setTimeout(() => removeEventListener('click', stop, { capture: true }));
  const back = () => { clearTimeout(late); delete carry.li.dataset.gap; for (const li of page.line.children) li.style.order = ''; }, late = setTimeout(() => { page.dropped = null; back(); settled(page); }, keeps ? FALLS_BACK : 0);
  if (!keeps || carry.place === carry.home) { back(); return; } page.dropped = back; delete carry.li.dataset.gap; flash([carry.li]); page.spots = spots(page.line); page.tell('Move', carry.li.dataset.card, carry.place);
}
const flash = all => { for (const li of all) { li.dataset.rzLit = ''; setTimeout(() => { delete li.dataset.rzLit; }, 1400); } };

const besideItsCard = (page, pop) => {
  const card = page.line.querySelector(`[data-card="${pop.dataset.rzOf}"]`)?.getBoundingClientRect(); if (!card || pop.dataset.sheet !== undefined || !pop.matches(':popover-open')) return;
  const { offsetWidth: wide, offsetHeight: high } = pop, right = card.right + 8, left = card.left - 8 - wide; pop.dataset.at = '';
  pop.style.setProperty('--x', `${Math.round(right + wide < innerWidth - 8 || left < 8 ? Math.min(right, innerWidth - wide - 8) : left)}px`); pop.style.setProperty('--y', `${Math.round(Math.max(8, Math.min(card.top, innerHeight - high - 8)))}px`);
};
const offTheCard = page => {
  const host = document.querySelector('.piu-toasts'), card = [...page.line.querySelectorAll('[data-turns], [data-rz-lit]')].at(-1); if (!host) return; host.removeAttribute('data-end');
  const over = () => { const a = card.getBoundingClientRect(), b = host.getBoundingClientRect(); return a.right > b.left && a.left < b.right && a.top < b.bottom && a.bottom > b.top ? a.bottom + 8 - b.top : 0; };
  if (!card || over() <= 0) return; if (stands() === DESK) host.dataset.end = ''; if (over() > 0) glide(page, over);
};

function listen(page) {
  const { home, line, signal } = page, on = (target, type, act, how = {}) => target.addEventListener(type, act, { signal, ...how }), whole = () => home.dataset.form === 'whole', isOver = () => document.querySelector('dialog[open], [popover]:popover-open:not([popover=manual])') !== null;
  const settle = () => { const was = stands(); measure(); if (stands() !== was) page.tell('Stands', stands() === DESK); sizeCards(page); sizeDraw(page); settled(page); };
  on(window, 'resize', () => { letGo(page, false); settle(); }); on(finger, 'change', settle);
  const sizes = new ResizeObserver(() => { if (page.wide !== page.cards.clientWidth) settle(); else sizeDraw(page); }); sizes.observe(page.cards); sizes.observe(home.querySelector('.rz-draw'));
  const seen = new MutationObserver(all => {
    if (all.some(({ target, type }) => target === line && type === 'childList')) laid(page); else if (all.some(({ target }) => target === home)) { sizeCards(page); settled(page); }
    if (all.some(({ attributeName }) => attributeName === 'data-rz-folded' || attributeName === 'data-form')) goOnAtDraw(page);
    if (all.some(({ target }) => target.nodeType === 3 || home.querySelector('.rz-draw').contains(target))) sizeDraw(page);
    if (all.some(({ target, attributeName }) => target === home && attributeName === 'data-form' || target.classList?.contains('rz-bucket'))) bring(page);
  });
  seen.observe(home, { attributes: true, attributeFilter: ['data-form', 'data-rz-folded', 'data-rz-rows', 'data-rz-look'] }); seen.observe(line, { childList: true }); seen.observe(home.querySelector('.rz-draw'), { subtree: true, childList: true, characterData: true }); seen.observe(home.querySelector('.rz-cards'), { subtree: true, attributes: true, attributeFilter: ['data-rz-lit'] });
  const toasts = new MutationObserver(all => { if (all.some(({ addedNodes }) => [...addedNodes].some(node => node.classList?.contains('piu-toast') || node.classList?.contains('piu-toasts')))) offTheCard(page); }); toasts.observe(document.body, { childList: true, subtree: true });
  page.watches = [sizes, seen, toasts];

  on(home, 'focusin', e => { if (e.target.closest('#rz-save [data-focus]')) e.target.select(); });
  on(line, 'focusin', e => { const li = e.target.closest('.rz-line > li'); page.held = li ? { li, at: [...line.children].indexOf(li) } : undefined; });
  on(document, 'focusin', e => { if (stands() === DESK && home.dataset.rzFolded !== undefined && e.target.matches('.rz-filter textarea')) page.tell('Unfold'); });
  on(document, 'toggle', e => { const pop = e.target; if (pop.dataset?.rzOf === undefined || e.newState !== 'open') return; if (pop.dataset.sheet === undefined) besideItsCard(page, pop); else glide(page, () => { const card = line.querySelector(`[data-card="${pop.dataset.rzOf}"]`)?.getBoundingClientRect(); return card ? Math.max(0, card.bottom + 8 - (innerHeight - pop.offsetHeight)) : 0; }); }, { capture: true });
  for (const type of ['scroll', 'resize']) on(window, type, () => { const pop = document.querySelector('.piu-pop[data-rz-of]:popover-open'); if (pop) besideItsCard(page, pop); }, { passive: true });

  on(home.querySelector('.rz-cards'), 'click', e => { const row = e.target.closest('.rz-bucket .what')?.closest('.rz-bucket'); if (row) flash(cardsIn(line).filter(li => li.dataset.in === row.dataset.bucket)); });
  const own = id => { for (const li of cardsIn(line)) li.toggleAttribute('data-rz-own', li.dataset.in === id); };
  on(home.querySelector('.rz-cards'), 'pointerover', e => { if (e.pointerType === 'mouse') own(e.target.closest('.rz-bucket')?.dataset.bucket); }); on(home.querySelector('.rz-cards'), 'pointerleave', () => own());

  on(document, 'pointerdown', e => {
    const li = e.target.closest('.rz-line > [data-card]'); if (!li || e.button || !e.isPrimary || page.carry || e.target.closest('.dots')) return;
    page.carry = { li, pointer: e.pointerId, x: e.clientX, y: e.clientY, x0: e.clientX, y0: e.clientY, touch: e.pointerType !== 'mouse' }; if (page.carry.touch) page.carry.timer = setTimeout(() => { if (page.carry?.li.isConnected) lift(page); else page.carry = null; }, HOLD);
  });
  on(document, 'pointermove', e => {
    const { carry } = page; if (carry?.pointer !== e.pointerId) return; if (carry.live) { e.preventDefault(); carryTo(page, e.clientX, e.clientY); return; } if (Math.hypot(e.clientX - carry.x0, e.clientY - carry.y0) < SLOP) return;
    if (carry.touch) { letGo(page, false); return; } Object.assign(carry, { x: e.clientX, y: e.clientY }); if (carry.li.isConnected) lift(page); else page.carry = null;
  });
  on(document, 'pointerup', e => { if (page.carry?.pointer === e.pointerId) letGo(page, true); }); on(document, 'pointercancel', e => { if (page.carry?.pointer === e.pointerId) letGo(page, false); });
  on(window, 'keydown', e => { if (e.key === 'Escape' && page.carry?.live) { e.preventDefault(); e.stopPropagation(); letGo(page, false); } }, { capture: true });
  on(line, 'touchmove', e => { if (page.carry?.live) e.preventDefault(); }, { passive: false }); on(document, 'dragstart', e => { if (e.target.closest?.('.rz-line')) e.preventDefault(); }); on(document, 'contextmenu', e => { if (page.carry?.touch) e.preventDefault(); });

  for (const type of ['keydown', 'pointerdown']) on(document, type, () => { page.wants = null; }, { capture: true });
  let wasOver = false; on(document, 'keydown', () => { wasOver = isOver(); }, { capture: true });
  on(document, 'keydown', e => { if (e.key === 'Escape' && !e.defaultPrevented && stands() === DOCK && whole() && !wasOver && root.dataset.filtering === undefined) { page.tell('Close'); home.querySelector('.rz-draw button').focus({ preventScroll: true }); } });
  let from = null; for (const type of ['touchstart', 'wheel']) on(document, type, e => { cancelAnimationFrame(page.gliding); from = stands() === DOCK && whole() && root.dataset.filtering === undefined && !e.target.closest?.('.piu-dock, dialog, [popover]') ? scrollY : null; }, { passive: true, capture: true });
  on(window, 'scroll', () => { if (from !== null && performance.now() > page.ownScroll && Math.abs(scrollY - from) > 24 && !page.carry?.live) { from = null; page.tell('Close'); } }, { passive: true });

  const board = home.querySelector('.rz-board'); let pull = null; const OPENS = 14, SHUTS = 40;
  on(board, 'pointerdown', e => {
    if (stands() !== DOCK || e.pointerType === 'mouse' && !e.target.closest('.rz-grip')) return; const opens = home.dataset.form === 'small', tight = 'rzTight' in root.dataset; pull = e.isPrimary && !e.button && root.dataset.filtering === undefined && (opens || whole() && (!tight || e.target.closest('.rz-grip'))) ? { x: e.clientX, y: e.clientY, by: 0, id: e.pointerId, opens } : null;
  });
  on(document, 'pointermove', e => {
    if (pull?.id !== e.pointerId || home.querySelector('.piu-levelmap[data-painting]')) return; const by = e.clientY - pull.y; if (!pull.live && (Math.abs(by) < 10 || Math.abs(by) < Math.abs(e.clientX - pull.x) * 1.4)) return; pull.live = true;
    if (!pull.opens) { pull.by = Math.max(0, by); board.style.translate = `0 ${pull.by}px`; } else if (by < -OPENS && !pull.done) { pull.done = true; page.tell('Open'); }
  });
  for (const type of ['pointerup', 'pointercancel']) on(document, type, e => {
    if (pull?.id !== e.pointerId) return; const { by, live } = pull, shuts = type === 'pointerup' && by >= SHUTS; if (by > 0 && !PIU.calm()) board.animate({ translate: [`0 ${by}px`, '0 0'] }, { ...MOVES, duration: shuts ? 220 : 160 }); board.style.translate = '';
    if (shuts) page.tell('Close'); if (live) { const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); }; addEventListener('click', stop, { capture: true, once: true }); setTimeout(() => removeEventListener('click', stop, { capture: true })); } pull = null;
  });
  on(board, 'touchmove', e => { if (pull?.live) e.preventDefault(); }, { passive: false });
}

export function start(home, server) {
  const ends = new AbortController(), page = { home, cards: home.querySelector('.rz-cards'), line: home.querySelector('.rz-line'), ownScroll: 0, spots: new Map(), signal: ends.signal, ends, tell: (what, ...with_) => { server.invokeMethodAsync(what, ...with_).catch(() => { }); } };
  pages.set(home, page); measure(); page.tell('Stands', stands() === DESK); sizeCards(page); sizeDraw(page); settled(page); listen(page); document.fonts.ready.then(() => sizeDraw(page));
}

export function again(home) {
  PIU.cameUp(home); scrollTo({ top: 0, behavior: 'instant' }); [...home.querySelectorAll('[data-at-a-desk], [data-by-thumb]')].find(way => way.checkVisibility())?.focus({ preventScroll: true });
}

const ROOM_BELOW = .75, ROOM_FOR_MORE = 4.5, LARGE_ON_A_SCREEN = 40;
function sizeField(home) {
  const play = home.querySelector('.rz-play'), field = play?.querySelector('.rz-field'), out = play?.querySelector('.rz-out'), by = em(); if (!field || !play.clientWidth) return;
  const bars = [home.querySelector('.piu-dock'), document.querySelector('.sh-slots')].reduce((high, bar) => high + (bar?.offsetHeight ?? 0), 0);
  const high = root.clientHeight - play.getBoundingClientRect().top - scrollY - (stands() === DOCK ? bars : 0) - (out ? out.offsetHeight + by : 0) - (home.dataset.more === undefined ? ROOM_BELOW : ROOM_FOR_MORE) * by;
  fill(play, field.childElementCount, high, home.dataset.rzScreen === undefined ? LARGE : LARGE_ON_A_SCREEN, home.matches('.rz-tour') ? { from: 1 } : null);
}
export function play(home) {
  const ends = new AbortController(), size = () => { watchTheField(); sizeField(home); }, settle = () => { measure(); size(); };
  const sizes = new ResizeObserver(() => sizeField(home)), seen = new MutationObserver(size), bars = new MutationObserver(size); let watched = null;
  const watchTheField = () => { const field = home.querySelector('.rz-play'); if (field === watched) return; if (watched) sizes.unobserve(watched); watched = field; if (field) sizes.observe(field); };
  pages.set(home, { ends, watches: [sizes, seen, bars] }); settle(); for (const [target, type] of [[window, 'resize'], [finger, 'change']]) target.addEventListener(type, settle, { signal: ends.signal });
  sizes.observe(home.querySelector('.rz-now, .rz-live')); seen.observe(home, { childList: true, subtree: true, attributes: true, attributeFilter: ['hidden'] }); bars.observe(root, { attributes: true, attributeFilter: ['class'] });
  if (!home.matches('.rz-match')) return; PIU.cameUp(home); scrollTo({ top: 0, behavior: 'instant' }); home.querySelector('h1').focus({ preventScroll: true });
}

export function stop(home) {
  const page = pages.get(home); if (!page) return; pages.delete(home); page.ends.abort(); for (const watch of page.watches) watch.disconnect();
  if (![...document.querySelectorAll('.rz')].some(other => pages.has(other))) for (const mark of ['rz', 'rzTight', 'rzInline', 'rzCarrying']) delete root.dataset[mark];
}

export const copies = text => navigator.clipboard.writeText(text).then(() => true, () => false);

const ON = 'on'; let shown = null, isLeaving = false, isLinkGone = false;
const onNow = () => new URL(location.href).searchParams.get(ON), addressOn = on => { const at = new URL(location.href); if (on === null) at.searchParams.delete(ON); else at.searchParams.set(ON, on); return at.href; };
const correct = on => { shown = on; if (onNow() !== on) history.replaceState(history.state, '', addressOn(on)); };
const withoutTheLink = () => {
  const { state } = history, at = location.pathname + location.search;
  history.replaceState({ ...state, ...state?.piuDialog && { piuDialog: new URL(at, location.href).href }, rzLinkGone: true }, '', at);
};
export function dropTheLink() { isLinkGone = true; withoutTheLink(); }
export function follow(server, on) {
  isLinkGone = !!history.state?.rzLinkGone; correct(on);
  PIU.onBack(() => {
    isLeaving = false; const to = onNow(), isOnTheLink = isLinkGone && location.hash !== ''; if (isOnTheLink) withoutTheLink();
    if (to === shown) return isOnTheLink; shown = to; server.invokeMethodAsync('Went', to).then(correct); return true;
  });
}
export function go(on) {
  if (on === shown || isLeaving) return;
  if (on === null && history.state?.rzCame) { isLeaving = true; history.back(); return; }
  if (on === null) { correct(on); return; }
  shown = on; history[history.state?.piuDialog ? 'replaceState' : 'pushState']({ rzCame: true, rzLinkGone: isLinkGone }, '', addressOn(on));
}
export function unfollow() { PIU.onBack(null); }
