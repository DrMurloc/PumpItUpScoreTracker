(() => {
  const PART = '[data-deck]', KEYED = ':scope > .key, :scope > .rail > .key, :scope > .lines > .key', EASE = 'cubic-bezier(.2,.8,.2,1)', RESTS = 180, SAME_HAND = 400, BEGINS = 9;
  const all = (what, within) => [...within.querySelectorAll(what)], idOf = el => el.dataset.key, named = (id, among) => among.find(el => idOf(el) === id), boxOf = el => el.getBoundingClientRect();
  const isDealt = (el, among) => el.dataset.is !== 'off' || among.every(each => each.dataset.is === 'off');
  const FOR_A_HAND = { preventScroll: true, focusVisible: false }, hold = (el, e) => { try { el.setPointerCapture(e.pointerId); } catch { } }, keep = e => { e.preventDefault(); e.stopPropagation(); };
  const hush = () => {
    const stop = () => { removeEventListener('click', keep, true); removeEventListener('pointerdown', stop, true); clearTimeout(late); }, late = setTimeout(stop, SAME_HAND);
    addEventListener('click', keep, true); addEventListener('pointerdown', stop, true);
  };

  const decks = new Map(), deckOf = el => { const name = el.dataset.deck; return decks.get(name) ?? decks.set(name, made()).get(name); };
  const made = () => {
    const parts = new Map(); let open = null, told = 0, soon = 0;
    const live = () => { for (const el of parts.keys()) if (!el.isConnected) parts.delete(el); return [...parts]; };
    const lying = () => live().map(([, part]) => part.found()).find(found => found.length > 0) ?? [], at = (id, among) => among.findIndex(el => idOf(el) === id);
    const beside = (by, among = lying()) => { const from = at(open, among), there = among.filter((el, i) => (i - from) * by > 0 && isDealt(el, among)).at(by > 0 ? 0 : -1); return there && idOf(there); };
    const show = (id, how) => { const among = lying(), by = Math.sign(at(id, among) - at(open, among)) || 1; open = id; for (const [, part] of live()) part.show(how, by); };
    const rest = el => {
      soon = 0; told++; const says = live().flatMap(([each]) => all(KEYED, each)).find(key => idOf(key) === open)?.querySelector('.piu-hide:not([hidden])').textContent; for (const [, part] of live()) part.rests?.(says);
      (el.isConnected ? el : live()[0]?.[0])?.dispatchEvent(new CustomEvent('chartopened', { bubbles: true, detail: { open, number: told } }));
    };
    const go = (id, how, el) => {
      if (id === undefined || (id === open && how !== 'press')) return; const isNew = id !== open; show(id, how); if (!isNew) return;
      clearTimeout(soon); soon = setTimeout(rest, RESTS, el); if (['reel', 'riffle'].includes(how) && navigator.userActivation?.hasBeenActive) navigator.vibrate?.(4);
    };
    const settle = opened => {
      const heard = live().map(([el]) => el.dataset.heard).filter(each => each !== undefined), isAhead = heard.length > 0 && (soon > 0 || Math.max(...heard) < told);
      const to = isAhead ? undefined : opened.map(el => el.dataset.open).find(id => id !== open && at(id, lying()) >= 0); if (to !== undefined) { clearTimeout(soon); soon = 0; show(to, 'page'); } for (const [, part] of live()) part.fit();
    };
    const join = (el, part) => { if (!live().length || at(open, lying()) < 0) open = el.dataset.open; parts.set(el, part); for (const [, each] of live()) each.fit(); };
    return { go, beside, settle, join, open: () => open, each: what => { for (const [, part] of live()) what(part); } };
  };

  const mark = (el, keys, open) => {
    for (const key of keys) {
      const on = idOf(key) === open, panel = `${el.dataset.deck}-${idOf(key)}`; if (key.getAttribute('aria-selected') !== String(on)) { key.setAttribute('aria-selected', String(on)); key.tabIndex = on ? 0 : -1; }
      if (!key.hasAttribute('aria-controls') && document.getElementById(panel)) key.setAttribute('aria-controls', panel);
    }
  };

  const reels = new WeakMap(), reelOf = (el, deck) => {
    const rail = el.querySelector(':scope > .rail'), frame = el.querySelector(':scope > .frame'), found = () => all(':scope > .key', rail);
    let keys = [], mid = [], base = [], drawn = [], aside = [], half = 0, full = 0, raf = 0, drag = null, set = Number.NaN, pos = 0, measured = '';
    const find = id => keys.findIndex(key => idOf(key) === id), clamp = x => Math.max(mid[0], Math.min(mid.at(-1), x));
    const fan = at => {
      if (!half || !mid.length) return; at = clamp(at); const b = Math.max(0, mid.findIndex(m => m >= at)), a = b && mid[b] > at ? b - 1 : b, t = a === b ? 0 : (at - mid[a]) / (mid[b] - mid[a]), ea = full - base[a], eb = full - base[b], room = (ea * (1 - t) + eb * t) / 2;
      keys.forEach((key, i) => {
        const o = i === a ? 1 - t : i === b ? t : 0, by = a === b ? Math.sign(i - a) * room : i < a ? -room : i > b ? room : i === a ? -eb * t / 2 : ea * (1 - t) / 2, now = `${o.toFixed(3)} ${by.toFixed(1)}`;
        aside[i] = by; if (drawn[i] !== now) { drawn[i] = now; key.style.setProperty('--o', o.toFixed(3)); key.style.translate = `${by.toFixed(1)}px`; key.style.scrollMargin = `0 ${(-by).toFixed(1)}px 0 ${by.toFixed(1)}px`; }
      });
    };
    const move = x => { pos = x; rail.scrollLeft = x - half; set = rail.scrollLeft; fan(x); }, still = () => { cancelAnimationFrame(raf); raf = 0; delete rail.dataset.slides; };
    const closest = x => keys.map((key, i) => i).filter(i => isDealt(keys[i], keys) || idOf(keys[i]) === deck.open()).reduce((a, i) => a < 0 || Math.abs(mid[i] - x) < Math.abs(mid[a] - x) ? i : a, -1);
    const pick = x => { const i = closest(x); if (i >= 0) deck.go(idOf(keys[i]), 'reel', el); };
    const glide = (i, pace, picks) => {
      still(); if (i < 0 || !half) return; const goal = mid[i]; if (PIU.calm()) { move(goal); if (picks) pick(goal); return; }
      let x = pos, last = 0; rail.dataset.slides = '';
      const step = now => {
        const passed = last ? Math.max(0, Math.min(48, now - last)) : 16; last = now; x += (goal - x) * (1 - Math.exp(-passed / pace)); const done = Math.abs(goal - x) < .5;
        move(done ? goal : x); if (picks) pick(x); if (done) still(); else raf = requestAnimationFrame(step);
      };
      raf = requestAnimationFrame(step);
    };
    const lies = i => mid[i] - pos + aside[i], slide = was => {
      keys.forEach((key, i) => {
        const from = was[i], to = lies(i); if (Math.abs(from - to) <= 1 || Math.min(Math.abs(from), Math.abs(to)) > half + full) return;
        key.querySelector('.pic').animate([{ transform: `translateX(${Math.max(-innerWidth, Math.min(innerWidth, from - to))}px)` }, { transform: 'none' }], { duration: 260, easing: EASE });
      });
    };
    const fit = () => {
      const now = found(), sizes = [rail.clientWidth, frame.offsetWidth, ...now.flatMap(key => [key.offsetLeft, key.offsetWidth])].join(); mark(el, now, deck.open());
      if (sizes === measured && now.every((key, i) => key === keys[i])) return;
      const isSwitched = half > 0 && half === rail.clientWidth / 2 && now.length === keys.length && now.every((key, i) => key === keys[i]), was = isSwitched && !PIU.calm() ? keys.map((key, i) => lies(i)) : null;
      still(); measured = sizes; keys = now; drawn = []; half = rail.clientWidth / 2; full = frame.offsetWidth; base = keys.map(key => key.offsetWidth); mid = keys.map((key, i) => key.offsetLeft + base[i] / 2);
      const i = find(deck.open()); if (half && i >= 0) move(mid[i]); if (was && half) slide(was);
    };
    const moved = () => {
      if (raf || drag?.on || !half || Math.abs(rail.clientWidth / 2 - half) > .5 || Math.abs(rail.scrollLeft - set) < 1) return;
      set = Number.NaN; pos = rail.scrollLeft + half; fan(pos); pick(pos);
    };
    reels.set(rail, moved); new ResizeObserver(fit).observe(rail);

    rail.addEventListener('pointerdown', e => { if (e.button) return; still(); set = rail.scrollLeft; drag = e.pointerType === 'mouse' ? { id: e.pointerId, x: e.clientX, from: rail.scrollLeft, at: e.timeStamp, last: e.clientX, speed: 0 } : null; });
    rail.addEventListener('pointermove', e => {
      if (drag?.id !== e.pointerId) return; if (!e.buttons) { drag = null; return; } const by = e.clientX - drag.x; if (!drag.on) { if (Math.abs(by) < 5) return; drag.on = true; hold(rail, e); rail.dataset.slides = ''; }
      const passed = Math.max(1, e.timeStamp - drag.at); drag.speed = .7 * (e.clientX - drag.last) / passed + .3 * drag.speed; drag.at = e.timeStamp; drag.last = e.clientX; move(drag.from - by + half); pick(pos);
    });
    const drop = () => { const was = drag; drag = null; if (!was?.on) return; hush(); glide(closest(clamp(pos - was.speed * 220)), 90, true); };
    for (const type of ['pointerup', 'pointercancel']) rail.addEventListener(type, drop);
    return {
      found, fit, show: how => { mark(el, keys, deck.open()); if (how !== 'reel') glide(find(deck.open()), how === 'riffle' ? 30 : 60); }, comesTo: (id, pace) => glide(find(id), pace),
      follows: (id, share) => { if (!half) return; still(); rail.dataset.slides = ''; const x = mid[find(deck.open())]; move(x + (id === undefined ? 0 : (mid[find(id)] - x) * share)); }
    };
  };

  const riffles = (box, el, deck, found, may) => {
    const follow = () => box.querySelector('.key[aria-selected=true]')?.focus(FOR_A_HAND); let held = null; const under = (x, y) => held.lying.reduce((a, { id, at }) => { const far = Math.hypot(Math.max(at.left - x, 0, x - at.right), Math.max(at.top - y, 0, y - at.bottom) * .8); return far < a.far ? { far, id } : a; }, { far: Infinity }).id;
    box.addEventListener('pointerdown', e => {
      const keys = found(); if (e.button || !keys.length || !may(e)) return; const on = e.target.closest('[data-key]');
      held = { pointer: e.pointerId, lying: keys.filter(key => isDealt(key, keys) || key === on).map(key => ({ id: idOf(key), at: boxOf(key) })) };
      hold(box, e); deck.go(under(e.clientX, e.clientY), 'riffle', el); follow();
    });
    box.addEventListener('pointermove', e => { if (held?.pointer !== e.pointerId) return; deck.go(under(e.clientX, e.clientY), 'riffle', el); follow(); });
    box.addEventListener('pointerup', () => { if (held) hush(); held = null; }); box.addEventListener('pointercancel', () => { held = null; });
    return () => held !== null;
  };

  const barsOf = (el, deck) => {
    const found = () => all(':scope > [data-key]', el), fit = () => { for (const bar of found()) bar.toggleAttribute('data-chosen', idOf(bar) === deck.open()); };
    riffles(el, el, deck, found, () => true); return { found, fit, show: fit };
  };

  const monthOf = (el, deck) => { const found = () => all(':scope > .key', el), fit = () => mark(el, found(), deck.open()); return { found, fit, show: fit }; };

  const paneOf = el => { for (let up = el.parentElement; up && up !== document.body; up = up.parentElement) if (up.scrollHeight > up.clientHeight + 1 && /auto|scroll/.test(getComputedStyle(up).overflowY)) return up; return null; };
  const ladderOf = (el, deck) => {
    const lines = el.querySelector(':scope > .lines'), cursor = lines.querySelector(':scope > .cursor'), found = () => all(':scope > .key', lines); let measured = '', places = new Map();
    const isHeld = riffles(lines, el, deck, found, e => !lines.closest('dialog') && (e.pointerType === 'mouse' || getComputedStyle(lines).touchAction === 'none'));
    const roll = isSmooth => {
      const pane = isHeld() ? null : paneOf(el), key = named(deck.open(), found()); if (!pane || !key) return; const [on, box] = [boxOf(key), boxOf(pane)];
      if (on.top < box.top + 48 || on.bottom > box.bottom - 48) pane.scrollBy({ top: on.top + on.height / 2 - box.top - box.height / 2, behavior: isSmooth && !PIU.calm() ? 'smooth' : 'instant' });
    };
    const frame = jumps => {
      const [x, y, w, h] = places.get(deck.open()) ?? []; if (!w) return; const isNew = jumps || !cursor.style.width; lines.toggleAttribute('data-slides', isNew);
      cursor.style.cssText = `translate:${x}px ${y}px;width:${w}px;height:${h}px`; if (isNew) { void cursor.offsetWidth; lines.removeAttribute('data-slides'); } roll(!isNew);
    };
    const fit = () => {
      const keys = found(), now = keys.map(key => [idOf(key), [key.offsetLeft, key.offsetTop, key.offsetWidth, key.offsetHeight]]); mark(el, keys, deck.open());
      if (now.join() === measured) return; measured = now.join(); places = new Map(now); frame(true);
    };
    new ResizeObserver(fit).observe(lines); return { found, fit, show: () => { mark(el, found(), deck.open()); frame(false); } };
  };

  const boardsOf = (el, deck) => {
    const table = el.querySelector(':scope > .table'), voice = el.querySelector(':scope > [role=status]'), found = () => all(':scope > .lies', table);
    let shut = 0, due = 0, last = 0, swipe = null, settling = null, push = 0, quiet = 0;
    const now = () => table.querySelector(':scope > [data-pos=now]'), over = () => boxOf(el).top - Number.parseFloat(getComputedStyle(el).scrollMarginTop);
    const seat = () => {
      const boards = found(), next = [[deck.open(), 'now'], [deck.beside(-1), 'before'], [deck.beside(1), 'after']].map(([id, pos]) => [named(id, boards), pos]).filter(([board]) => board);
      for (const board of boards) if (board.dataset.pos !== undefined && !next.some(([each]) => each === board)) board.removeAttribute('data-pos');
      for (const [board, pos] of next) { if (board.dataset.pos !== pos) board.dataset.pos = pos; board.style.top = ''; }
      if (next[0]) next[0][0].inert = false; clearTimeout(shut); shut = setTimeout(() => { for (const board of found()) if (board.dataset.pos !== 'now' && !board.inert) board.inert = true; }, 250);
    };
    const swap = () => { due = 0; const from = now(), hadFocus = from?.contains(document.activeElement); seat(); if (hadFocus && now() !== from) { now().tabIndex = -1; now().focus({ preventScroll: true }); } if (over() < 0) el.scrollIntoView({ block: 'start', inline: 'nearest', behavior: 'instant' }); };
    const show = (how, by) => {
      const from = now(); if (from && idOf(from) === deck.open()) return; const isQuick = performance.now() - last < 150; last = performance.now();
      if (['reel', 'riffle'].includes(how)) { due ||= requestAnimationFrame(() => setTimeout(swap)); return; }
      swap(); if (how !== 'swipe' && !isQuick && !PIU.calm()) now()?.animate([{ translate: `${by * 24}px 0`, opacity: .4 }, { translate: '0 0', opacity: 1 }], { duration: 170, easing: EASE });
    };
    const fit = () => { if (!swipe?.on && !settling && !due) seat(); };

    const arrive = () => { const was = settling; settling = null; if (!was) return; was.run.onfinish = null; was.run.cancel(); if (was.next) deck.go(was.next, 'swipe', el); };
    el.addEventListener('pointerdown', e => { if (e.pointerType === 'mouse' || !e.isPrimary) return; arrive(); swipe = { id: e.pointerId, x: e.clientX, y: e.clientY, at: e.timeStamp, by: 0, speed: 0, on: false }; });
    el.addEventListener('pointermove', e => {
      if (swipe?.id !== e.pointerId) return; let x = e.clientX - swipe.x; const y = e.clientY - swipe.y;
      if (!swipe.on) {
        if (Math.abs(x) < BEGINS) return; if (Math.abs(y) > Math.abs(x)) { swipe = null; return; }
        const start = Math.sign(x) * BEGINS; Object.assign(swipe, { on: true, x: swipe.x + start, wide: el.offsetWidth }); x -= start; hold(el, e);
        const top = Math.max(0, -over()); for (const board of all(':scope > :is([data-pos=before], [data-pos=after])', table)) board.style.top = `${top}px`;
      }
      const to = deck.beside(-Math.sign(x)), by = to === undefined ? x * .22 : x, passed = Math.max(1, e.timeStamp - swipe.at);
      swipe.speed = .7 * (by - swipe.by) / passed + .3 * swipe.speed; Object.assign(swipe, { at: e.timeStamp, by, to }); table.style.translate = `${by}px 0`; deck.each(part => part.follows?.(to, Math.min(1, Math.abs(by) / swipe.wide)));
    });
    const lift = e => {
      if (swipe?.id !== e.pointerId) return; const was = swipe; swipe = null; if (!was.on) return; hush();
      const isFar = Math.abs(was.by) > was.wide * .28, isFlicked = Math.abs(was.speed) > .35 && Math.sign(was.speed) === Math.sign(was.by), next = e.type === 'pointerup' && (isFar || isFlicked) ? was.to : undefined, end = next === undefined ? 0 : Math.sign(was.by) * (was.wide + 8);
      const takes = PIU.calm() ? 1 : Math.max(90, Math.min(240, Math.abs(end - was.by) / Math.max(Math.abs(was.speed), 1.6))); deck.each(part => part.comesTo?.(next ?? deck.open(), takes / 3.5));
      table.style.translate = ''; const run = table.animate([{ translate: `${was.by}px 0` }, { translate: `${end}px 0` }], { duration: takes, easing: 'cubic-bezier(.2,.8,.3,1)' }); settling = { run, next }; run.onfinish = arrive;
    };
    for (const type of ['pointerup', 'pointercancel']) el.addEventListener(type, lift);
    el.addEventListener('wheel', e => {
      if (Math.abs(e.deltaX) < Math.abs(e.deltaY) * 1.4) return; e.preventDefault(); clearTimeout(quiet); quiet = setTimeout(() => { push = 0; }, 160); if (push === null) return;
      push += e.deltaX; if (Math.abs(push) > 60) { deck.go(deck.beside(Math.sign(push)), 'key', el); push = null; }
    }, { passive: false });
    return { found, fit, show, rests: says => { if (says && !document.activeElement.matches(`${PART} .key`)) voice.textContent = says; } };
  };

  const KINDS = [['.piu-deck[data-size=reel]', reelOf], ['.piu-deck[data-size=ladder]', ladderOf], ['.piu-activity', barsOf], ['.piu-swipeboards', boardsOf], ['.piu-monthdeck', monthOf]], known = new WeakSet();
  const changes = new MutationObserver(seen => {
    const changed = new Map(); for (const { target, attributeName } of seen) { const el = target.closest(PART); if (el) changed.set(deckOf(el), [...changed.get(deckOf(el)) ?? [], ...attributeName === 'data-open' ? [el] : []]); }
    for (const [deck, opened] of changed) deck.settle(opened);
  });
  const BUSY = 'dialog[open], :popover-open:not([popover=manual])', TYPES = 'input, textarea, select, [contenteditable], [role=menu] *';
  const partFor = on => { const el = on.closest?.(PART); if (el) return el; const shown = on === document.body ? all(PART, document).filter(each => each.checkVisibility()) : []; return new Set(shown.map(each => each.dataset.deck)).size === 1 ? shown[0] : null; };
  let isListening = false;
  const listen = () => {
    if (isListening) return; isListening = true;
    addEventListener('scroll', e => { const moved = reels.get(e.target); if (!moved) return; e.stopPropagation(); moved(); }, { capture: true, passive: true });
    document.addEventListener('click', e => { const key = e.target.closest?.(`${PART} .key`), el = key?.closest(PART); if (!el) return; key.focus(e.detail > 0 ? FOR_A_HAND : { preventScroll: true }); deckOf(el).go(idOf(key), 'press', el); });
    document.addEventListener('keydown', e => {
      const by = { ArrowRight: 1, ArrowLeft: -1 }[e.key], up = { ArrowDown: 1, ArrowUp: -1 }[e.key]; if (!(by || up) || e.defaultPrevented || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey || e.target.closest?.(TYPES)) return;
      const el = partFor(e.target), isMonth = e.target !== document.body && el?.matches('.piu-monthdeck'); if (!el || (up && !isMonth && !el.matches('[data-size=ladder]')) || (document.querySelector(BUSY) && !el.closest(BUSY))) return;
      const deck = deckOf(el), keys = all(KEYED, el), side = named(deck.open(), keys)?.dataset.t, isOn = el.contains(document.activeElement); e.preventDefault();
      deck.go(by || isMonth ? deck.beside(by ?? up) : deck.beside(up, keys.filter(key => key.dataset.t === side)), 'key', el); if (isOn) named(deck.open(), keys)?.focus({ preventScroll: true });
    });
  };
  PIU.arrives(PART, el => {
    const kind = KINDS.find(([what]) => el.matches(what)); if (!kind || known.has(el)) return; known.add(el); listen();
    const deck = deckOf(el), table = el.querySelector(':scope > .table'); deck.join(el, kind[1](el, deck));
    changes.observe(el, { attributes: true, childList: true, subtree: !table, attributeFilter: ['data-open', 'data-heard', 'data-is'] }); if (table) changes.observe(table, { childList: true });
  });
})();
