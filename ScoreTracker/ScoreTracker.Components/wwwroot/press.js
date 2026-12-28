(() => {
  const picture = ':scope > .piu-icon:not([data-end], [data-tick])', make = (tag, given) => Object.assign(document.createElement(tag), given);
  const working = (b, on) => {
    b.querySelector(':scope > [data-pad]')?.remove();
    if (!on) { for (const name of ['aria-busy', 'data-working', 'data-bare']) b.removeAttribute(name); return; }
    const pad = make('span', { className: 'piu-pad' }); pad.dataset.pad = ''; pad.style.setProperty('--pad', '1.125rem'); pad.setAttribute('aria-hidden', 'true'); pad.append(...Array.from({ length: 5 }, () => make('i')));
    b.setAttribute('aria-busy', 'true'); b.dataset.working = ''; if (!b.querySelector(picture)) b.dataset.bare = ''; b.append(pad);
  };
  Object.assign(PIU, { working });
})();
(() => {
  const STAYS = 2000, shown = new Map(), thumb = matchMedia('(pointer: coarse)'), isMac = /Mac|iP/.test(navigator.platform);
  const make = (tag, given) => Object.assign(document.createElement(tag), given), over = b => b.closest('dialog') ?? document.body;
  const later = text => new ClipboardItem({ 'text/plain': text.then(words => new Blob([words], { type: 'text/plain' })) });
  const write = async (text, b) => {
    try { await (typeof text === 'string' ? navigator.clipboard.writeText(text) : navigator.clipboard.write([later(text)])); return true; } catch { }
    const box = make('textarea', { value: await text, readOnly: true, className: 'piu-hide' }), had = document.activeElement; over(b).append(box); box.select();
    const copied = document.execCommand('copy'); box.remove(); had?.focus({ preventScroll: true }); return copied;
  };

  const voice = make('div', { className: 'piu-hide' }); voice.setAttribute('role', 'status');
  const aloud = (words, b) => { voice.textContent = ''; over(b).append(voice); setTimeout(() => { voice.textContent = words; }, 60); };
  const rest = b => {
    const { late, marks } = shown.get(b) ?? {}; clearTimeout(late); marks?.forEach(mark => mark.remove()); shown.delete(b);
    b.removeAttribute('data-done'); b.removeAttribute('data-worded'); b.style.width = '';
  };
  const onIt = (b, words, height) => {
    if (!b.querySelector(':scope > .label')) return null;
    const label = make('span', { className: 'label', textContent: words }); label.dataset.said = ''; b.append(label); b.dataset.worded = '';
    if (b.scrollWidth <= b.clientWidth && b.offsetHeight <= Math.ceil(height)) return label;
    label.remove(); b.removeAttribute('data-worded'); return null;
  };
  const aboveIt = (b, words, at) => {
    const tip = make('div', { className: 'piu-tip', popover: 'manual', textContent: words }); tip.dataset.said = ''; tip.setAttribute('aria-hidden', 'true'); over(b).append(tip); tip.showPopover();
    tip.style.left = `${Math.max(8, Math.min(at.left + (at.width - tip.offsetWidth) / 2, document.documentElement.clientWidth - tip.offsetWidth - 8))}px`;
    tip.style.top = `${at.top > tip.offsetHeight + 14 ? at.top - tip.offsetHeight - 7 : at.bottom + 7}px`; return tip;
  };
  const done = (b, words, art) => {
    rest(b); const at = b.getBoundingClientRect(), tick = art?.cloneNode(true); b.style.width = getComputedStyle(b).width; b.dataset.done = 'yes'; if (tick) b.append(tick);
    shown.set(b, { marks: [tick, onIt(b, words, at.height) ?? aboveIt(b, words, at)].filter(Boolean), late: setTimeout(rest, STAYS, b) }); aloud(words, b);
  };
  const handBox = (by, text = by.dataset.copy) => {
    const [title, press, hold] = by.dataset.hand.split('|'), box = make('div', { className: 'piu-float', popover: 'auto' }), field = make('textarea', { value: text, readOnly: true, spellcheck: false, rows: Math.min(6, text.split('\n').length) });
    box.dataset.byhand = ''; box.setAttribute('role', 'dialog'); for (const each of [box, field]) each.setAttribute('aria-label', title);
    box.append(make('b', { textContent: title }), field, make('small', { textContent: thumb.matches ? hold : press.replace('{0}', isMac ? '\u2318C' : 'Ctrl+C') })); return box;
  };
  const copied = (b, by) => done(b, by.dataset.said, b === by ? null : by.querySelector('[data-tick]'));
  const byHand = (b, by = b, text = by.dataset.copy) => {
    const box = handBox(by, text), field = box.querySelector('textarea'); rest(b); over(b).append(box); b.focus({ preventScroll: true });
    box.addEventListener('toggle', e => { if (e.newState === 'closed') box.remove(); }); field.addEventListener('copy', () => setTimeout(() => { box.hidePopover(); copied(b, by); }));
    box.showPopover(); PIU.place(box, b); field.focus({ preventScroll: true }); field.select();
  };
  const copy = async (text, b, by) => { if (await write(text, b)) copied(b, by); else byHand(b, by, await text); };

  const pictureOf = async address => { try { const all = await (await fetch(address)).blob(), files = [new File([all], `picture.${all.type.split('/')[1]}`, { type: all.type })]; return navigator.canShare?.({ files }) ? { files } : {}; } catch { return {}; } };
  const share = async b => {
    const given = { title: b.dataset.title ?? document.title, url: new URL(b.dataset.share, location.href).href }; if (!thumb.matches || !navigator.share) { await copy(given.url, b, b); return; }
    if (b.dataset.picture) { PIU.working(b, true); Object.assign(given, await pictureOf(b.dataset.picture)); PIU.working(b, false); }
    try { await navigator.share(given); } catch (e) { if (e.name !== 'AbortError') await copy(given.url, b, b); }
  };

  const waiting = new WeakMap(), secretOf = box => new Promise(given => waiting.set(box, [...waiting.get(box) ?? [], given]));
  PIU.arrives('.piu-code > data', ({ value, parentElement: box }) => { waiting.get(box)?.forEach(given => given(value)); waiting.delete(box); });
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-copy], [data-copy-secret], [data-share]'), b = by?.matches('.piu-menu > *') ? PIU.openerOf(by.parentElement) : by; if (!b || by.disabled || by.ariaBusy === 'true') return;
    if (by.dataset.share === undefined) void copy(by.dataset.copy ?? secretOf(by.closest('.piu-code')), b, by); else void share(by);
  });
  Object.assign(PIU, { byHand, handBox });
})();
(() => {
  const SOON = 500, BOX = '.piu-confirm', LINE = '[data-asks]:not(button), li, tr', ROW = '.piu-actions, .piu-row, .foot', MARKS = ['asking', 'asked', 'through', 'live', 'wide'];
  const all = (what, within) => [...within.querySelectorAll(what)], tall = el => el.getBoundingClientRect().height;
  let at = null;
  const lineOf = c => c.closest(LINE) ?? c.closest(ROW) ?? c;
  const grow = async (line, change) => {
    const from = tall(line); change(from); const to = tall(line); if (Math.abs(from - to) <= .5 || !to || PIU.calm()) return;
    await Promise.allSettled([line.animate({ height: [`${from}px`, `${to}px`], overflow: ['clip', 'clip'] }, { duration: 200, easing: 'ease-out' }).finished]);
  };
  const dress = (c, line, height) => {
    const q = c.querySelector(':scope > .ask'), { tone } = c.dataset; c.dataset.asking = tone; q.hidden = false; line.style.minHeight = `${height}px`;
    if (line !== c) { line.dataset.asked = tone; for (let each = c; each !== line; each = each.parentElement) each.dataset.through = ''; }
    if (line.matches(`${LINE}, .foot, .foot *`)) c.dataset.wide = '';
    if (line.matches('tr')) line.style.height = `${Math.max(height, q.offsetHeight)}px`;
  };
  const undress = ({ c, line, q }) => {
    line.style.minHeight = line.style.height = ''; for (const each of [line, c, ...all('[data-through]', line)]) for (const mark of MARKS) delete each.dataset[mark];
    q.hidden = true; q.removeAttribute('data-failed');
  };
  const answersOf = q => ({ yes: q.querySelector('[data-yes]'), no: q.querySelector('[data-no]') });

  const standing = by => {
    const line = lineOf(by), menu = by.closest('.piu-menu'), around = []; for (let each = line.parentElement; each && each !== document.body; each = each.parentElement) around.push(each);
    return { back: menu && PIU.openerOf(menu) || by, line, next: line.nextElementSibling ?? line.previousElementSibling, around };
  };
  const placeIn = el => { if (!el?.isConnected) return null; return el.matches('button, a') ? el : el.querySelector('[data-ask]') ?? all('button', el).at(-1) ?? el.querySelector('a'); };
  const isLeft = ({ q, around }) => { const on = document.activeElement ?? document.body; return on === document.body || q.contains(on) || on.contains(around[0]); };
  const isSeen = el => el?.checkVisibility(), placeBy = ({ back, line, next }) => [back, line, next].map(placeIn).find(isSeen);
  let reached = null;
  const goOn = place => {
    const to = placeBy(place) ?? place.around.find(isSeen); if (!to) return null;
    if (to.tabIndex < 0) to.tabIndex = -1; reached = to; to.focus({ preventScroll: true }); return to;
  };
  addEventListener('keydown', e => { if (e.repeat && e.key === 'Enter' && e.target === reached) e.preventDefault(); }, true);
  const watch = new MutationObserver(seen => {
    if (!at) return; if (seen.some(({ target, type }) => type === 'attributes' && target === at.c)) heard();
    if (at && !at.c.isConnected) { const was = at; at = null; watch.disconnect(); undress(was); if (isLeft(was)) goOn(was); }
  });

  const open = (c, by, isQuiet) => {
    if (at?.busy || at?.c === c) return; if (at) shut();
    const line = lineOf(c), q = c.querySelector(':scope > .ask'), { back } = standing(by);
    at = { ...standing(c), c, q, by, back, since: isQuiet ? -SOON : performance.now() };
    if (back === by) by.setAttribute('aria-expanded', 'true'); watch.observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-answer'] });
    if (isQuiet) { dress(c, line, tall(line)); return; } c.dataset.live = '';
    void grow(line, height => dress(c, line, height)).then(() => q.scrollIntoView({ block: 'nearest' })); answersOf(q).no.focus({ preventScroll: true });
  };
  const shut = goesBack => {
    const was = at; at = null; watch.disconnect(); if (was.by.hasAttribute('aria-expanded')) was.by.setAttribute('aria-expanded', 'false');
    void grow(was.line, () => undress(was)); if (goesBack) was.back?.focus({ preventScroll: true });
  };
  const letGo = () => { const { yes, no } = answersOf(at.q); at.busy = no.disabled = false; PIU.working(yes, false); };
  const heard = () => {
    const was = at; letGo();
    if (at.c.dataset.answer.startsWith('ok')) { const goes = isLeft(was); shut(); if (goes) goOn(was); } else void grow(was.line, () => { was.q.dataset.failed = ''; });
  };
  PIU.afterADrop(() => { if (at?.busy) letGo(); });

  const isSoon = press => at && !at.busy && press.timeStamp - at.since < SOON;
  addEventListener('click', e => {
    if (!isSoon(e) && !(at?.busy && at.line.contains(e.target))) return; e.preventDefault(); e.stopImmediatePropagation(); if (at.busy) return;
    at.since = e.timeStamp; answersOf(at.q).no.focus({ preventScroll: true }); at.q.querySelector('.answers').getAnimations().forEach(each => { each.currentTime = 0; each.play(); });
  }, true);
  document.addEventListener('click', e => {
    if (!e.target.closest) return; const by = e.target.closest('[data-ask], [commandfor]'), c = by?.dataset.ask === undefined ? document.getElementById(by?.getAttribute('commandfor')) : by.closest(BOX);
    if (c?.matches(BOX)) { open(c, by); return; } if (!at || at.busy) return;
    const { yes, no } = answersOf(at.q), pressed = e.target.closest('button');
    if (pressed === no) shut(true); else if (pressed === yes) { at.busy = no.disabled = true; PIU.working(yes, true); } else if (!at.line.contains(e.target)) shut();
  });
  for (const type of ['close', 'toggle']) document.addEventListener(type, e => { if (at && !at.busy && !at.q.checkVisibility() && e.target.contains(at.c)) shut(); }, true);
  addEventListener('keydown', e => { if (e.key !== 'Escape' || !at?.q.checkVisibility() || e.isComposing) return; e.preventDefault(); e.stopImmediatePropagation(); if (!at.busy) shut(true); }, true);

  const asks = (c, isStill) => { if (isStill) dress(c, lineOf(c), 0); else open(c, c.querySelector('[data-ask]'), true); };
  Object.assign(PIU, { asks, standing, placeBy, goOn });
})();
(() => {
  const HALF_A_SECOND = 500, NEAR = 24, STEP = 12, REACH = [-2, -1, 0, 1, 2], HOLDS = '[data-settles]', PRESSED = 'button, a, label, input, select, textarea, summary, [role=option]', BAR = '.piu-dock', IN_A_BAR = `${BAR}, ${BAR} > .in, ${BAR} > .in > :is(.main, .side)`;
  const came = new WeakMap(); let first = null, isLost = false;
  const pressed = el => { const by = el?.closest?.(PRESSED) ?? null; return by?.closest('label')?.control ?? by; };
  const around = (x, y) => REACH.flatMap(down => REACH.map(across => pressed(document.elementFromPoint(x + across * STEP, y + down * STEP)))), stepsTo = far => Math.round(far / STEP) + REACH.at(-1);
  const isSomethingElse = ({ target, clientX, clientY }) => { const to = pressed(target); return to !== null && to !== first.on && to !== first.around[stepsTo(clientY - first.y) * REACH.length + stepsTo(clientX - first.x)]; };
  const isSecond = e => first !== null && e.timeStamp - first.at < HALF_A_SECOND && Math.hypot(e.clientX - first.x, e.clientY - first.y) < NEAR && isSomethingElse(e);
  const justCame = e => { for (let el = e.target; el; el = el.parentElement) if (e.timeStamp - came.get(el) < HALF_A_SECOND) return el; return null; };
  const settle = e => {
    if (!e.isTrusted || !e.target.closest?.(HOLDS)) return; const isPress = e.type === 'click', hasAPlace = !isPress || e.detail > 0; if (e.type === 'pointerdown') isLost = false;
    const box = justCame(e); if (box || hasAPlace && (isLost || isSecond(e))) { isLost = !isPress; if (e.type !== 'pointerdown') e.preventDefault(); e.stopImmediatePropagation(); if (box) came.set(box, e.timeStamp); else if (first) first.at = e.timeStamp; return; }
    if (isPress && hasAPlace) first = { at: e.timeStamp, x: e.clientX, y: e.clientY, on: pressed(e.target), around: around(e.clientX, e.clientY) };
  };
  const holdsAButton = node => node.nodeType === 1 && (node.matches('button, a') || node.querySelector('button, a') !== null);
  const watch = new MutationObserver(seen => {
    for (const { type, target, addedNodes } of seen) if (type === 'attributes' ? target.matches('dialog[open]') : target.matches(IN_A_BAR) && [...addedNodes].some(holdsAButton)) came.set(target.closest(`dialog, ${BAR}`), performance.now());
  });
  let isListening = false;
  PIU.arrives(HOLDS, place => {
    watch.observe(place, { subtree: true, childList: true, attributes: true, attributeFilter: ['open'] }); if (isListening) return; isListening = true;
    for (const type of ['pointerdown', 'mousedown', 'click']) addEventListener(type, settle, true);
  });
  Object.assign(PIU, { cameUp: box => { came.set(box, performance.now()); } });
})();
