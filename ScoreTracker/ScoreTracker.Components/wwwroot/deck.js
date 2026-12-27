(() => {
  const PART = '[data-deck]', RESTS = 180, STILL_THE_SAME_HAND = 400, all = (what, within) => [...within.querySelectorAll(what)], isOff = key => key.dataset.is === 'off', isDealt = (key, among) => !isOff(key) || among.every(isOff);
  const keep = e => { e.preventDefault(); e.stopPropagation(); };
  const hush = () => {
    const stop = () => { removeEventListener('click', keep, true); removeEventListener('pointerdown', stop, true); clearTimeout(late); }, late = setTimeout(stop, STILL_THE_SAME_HAND);
    addEventListener('click', keep, true); addEventListener('pointerdown', stop, true);
  };
  const mark = (keys, id) => { for (const key of keys) { const on = key.dataset.key === id; if (on === (key.getAttribute('aria-selected') === 'true')) continue; key.setAttribute('aria-selected', String(on)); key.tabIndex = on ? 0 : -1; } };

  const decks = new Map(), deckOf = name => decks.get(name) ?? decks.set(name, made()).get(name);
  const made = () => {
    const parts = new Map(); let open = null, told = 0, soon = 0;
    const live = () => { for (const el of parts.keys()) if (!el.isConnected) parts.delete(el); return [...parts]; };
    const keys = () => live().map(([, part]) => part.keys()).find(found => found.length > 0) ?? [], at = (id, within) => within.findIndex(key => key.dataset.key === id);
    const beside = (by, among = keys()) => { const from = at(open, among), on = among.filter((key, i) => (i - from) * by > 0 && isDealt(key, among)); return on.at(by > 0 ? 0 : -1)?.dataset.key; };
    const show = (id, how) => {
      const within = keys(), by = Math.sign(at(id, within) - at(open, within)) || 1; open = id;
      for (const [, part] of live()) { mark(part.keys(), open); part.show(how, by); }
    };
    const tell = el => { clearTimeout(soon); soon = setTimeout(() => { soon = 0; told++; (el.isConnected ? el : live()[0]?.[0])?.dispatchEvent(new CustomEvent('chartopened', { bubbles: true, detail: { open, number: told } })); }, RESTS); };
    const go = (id, how, el) => {
      if (id === undefined || (id === open && how !== 'press')) return; const isNew = id !== open; show(id, how); if (!isNew) return; tell(el);
      if (['reel', 'riffle'].includes(how) && navigator.userActivation?.hasBeenActive) navigator.vibrate?.(4);
    };
    const settle = changed => {
      const heard = Math.max(0, ...live().map(([el]) => +(el.dataset.heard ?? told))), to = !soon && heard >= told && changed.map(el => el.dataset.open).find(id => id !== open && at(id, keys()) >= 0);
      if (to) show(to, 'page'); for (const [, part] of live()) { mark(part.keys(), open); part.fit(); }
    };
    return { parts, go, beside, settle, open: () => open, start: id => { if (!live().length || at(open, keys()) < 0) open = id; } };
  };

  const reels = new WeakMap(), reelOf = (el, deck) => {
    const rail = el.querySelector(':scope > .rail'), frame = el.querySelector(':scope > .frame'), found = () => all(':scope > .key', rail);
    let keys = [], mid = [], base = [], drawn = [], half = 0, full = 0, raf = 0, drag = null, set = NaN, pos = 0, measured = '';
    const clamp = x => Math.max(mid[0], Math.min(mid.at(-1), x)), find = id => keys.findIndex(key => key.dataset.key === id);
    const fan = at => {
      if (!half || !mid.length) return; at = clamp(at); const b = Math.max(0, mid.findIndex(m => m >= at)), a = b && mid[b] > at ? b - 1 : b, t = a === b ? 0 : (at - mid[a]) / (mid[b] - mid[a]), ea = full - base[a], eb = full - base[b], room = (ea * (1 - t) + eb * t) / 2;
      keys.forEach((key, i) => {
        const o = i === a ? 1 - t : i === b ? t : 0, by = a === b ? Math.sign(i - a) * room : i < a ? -room : i > b ? room : i === a ? -eb * t / 2 : ea * (1 - t) / 2, now = `${o.toFixed(3)} ${by.toFixed(1)}`;
        if (drawn[i] !== now) { drawn[i] = now; key.style.setProperty('--o', o.toFixed(3)); key.style.translate = `${by.toFixed(1)}px`; }
      });
    };
    const move = x => { pos = x; rail.scrollLeft = x - half; set = rail.scrollLeft; fan(x); }, still = () => { cancelAnimationFrame(raf); raf = 0; delete rail.dataset.slides; };
    const closest = x => { return keys.map((key, i) => i).filter(i => isDealt(keys[i], keys) || keys[i].dataset.key === deck.open()).reduce((a, i) => Math.abs(mid[i] - x) < Math.abs(mid[a] - x) ? i : a); };
    const pick = x => { if (keys.length) deck.go(keys[closest(x)].dataset.key, 'reel', el); };
    const glide = (i, pace, picks) => {
      still(); if (i < 0 || !half) return; const goal = mid[i]; if (PIU.calm()) { move(goal); if (picks) pick(goal); return; }
      let x = pos, last = 0; rail.dataset.slides = '';
      const step = now => {
        const passed = last ? Math.max(0, Math.min(48, now - last)) : 16; last = now; x += (goal - x) * (1 - Math.exp(-passed / pace)); const done = Math.abs(goal - x) < .5;
        move(done ? goal : x); if (picks) pick(x); if (done) still(); else raf = requestAnimationFrame(step);
      };
      raf = requestAnimationFrame(step);
    };
    const fit = () => {
      const now = found(), sizes = [rail.clientWidth, frame.offsetWidth, ...now.flatMap(key => [key.offsetLeft, key.offsetWidth])].join(); if (sizes === measured && now.every((key, i) => key === keys[i])) return;
      still(); measured = sizes; keys = now; drawn = []; half = rail.clientWidth / 2; full = frame.offsetWidth; base = keys.map(key => key.offsetWidth); mid = keys.map((key, i) => key.offsetLeft + base[i] / 2);
      const i = find(deck.open()); if (half && i >= 0) move(mid[i]);
    };
    const moved = () => {
      if (raf || drag?.on || !half || Math.abs(rail.clientWidth / 2 - half) > .5 || Math.abs(rail.scrollLeft - set) < 1) return;
      set = NaN; pos = rail.scrollLeft + half; fan(pos); pick(pos);
    };
    reels.set(rail, moved); new ResizeObserver(fit).observe(rail);

    rail.addEventListener('pointerdown', e => { if (e.button) return; still(); set = rail.scrollLeft; drag = e.pointerType === 'mouse' ? { id: e.pointerId, x: e.clientX, from: rail.scrollLeft, at: e.timeStamp, last: e.clientX, speed: 0 } : null; });
    rail.addEventListener('pointermove', e => {
      if (drag?.id !== e.pointerId) return; const by = e.clientX - drag.x; if (!drag.on) { if (Math.abs(by) < 5) return; drag.on = true; rail.setPointerCapture(e.pointerId); rail.dataset.slides = ''; }
      const passed = Math.max(1, e.timeStamp - drag.at); drag.speed = .7 * (e.clientX - drag.last) / passed + .3 * drag.speed; drag.at = e.timeStamp; drag.last = e.clientX; move(drag.from - by + half); pick(pos);
    });
    const drop = () => { const was = drag; drag = null; if (!was?.on) return; hush(); glide(closest(clamp(pos - was.speed * 220)), 90, true); };
    for (const type of ['pointerup', 'pointercancel']) rail.addEventListener(type, drop);
    rail.addEventListener('click', e => { const key = e.target.closest('.key'); if (!key) return; key.focus({ preventScroll: true }); deck.go(key.dataset.key, 'press', el); });
    return { keys: found, fit, show: how => { if (how !== 'reel') glide(find(deck.open()), how === 'riffle' ? 30 : 60); } };
  };

  const KINDS = [['.piu-deck[data-size=reel]', reelOf]], reacts = new WeakSet();
  const changes = new MutationObserver(seen => {
    const changed = new Map(); for (const { target, attributeName } of seen) { const el = target.closest(PART); if (el) changed.set(el, [...changed.get(el) ?? [], ...attributeName === 'data-open' ? [el] : []]); }
    for (const name of new Set([...changed.keys()].map(el => el.dataset.deck))) deckOf(name).settle([...changed].filter(([el]) => el.dataset.deck === name).flatMap(([, opened]) => opened));
  });
  let isListening = false;
  const listen = () => {
    if (isListening) return; isListening = true;
    addEventListener('scroll', e => { const moved = reels.get(e.target); if (!moved) return; e.stopPropagation(); moved(); }, { capture: true, passive: true });
    document.addEventListener('keydown', e => {
      const by = { ArrowRight: 1, ArrowLeft: -1 }[e.key], el = e.target.closest?.(PART); if (!by || !el || e.defaultPrevented || e.altKey || e.ctrlKey || e.metaKey) return;
      const deck = deckOf(el.dataset.deck); e.preventDefault(); deck.go(deck.beside(by), 'key', el); el.querySelector('.key[aria-selected=true]')?.focus({ preventScroll: true });
    });
  };
  PIU.arrives(PART, el => {
    const kind = KINDS.find(([what]) => el.matches(what)); if (!kind || reacts.has(el)) return; reacts.add(el); listen();
    const deck = deckOf(el.dataset.deck); deck.start(el.dataset.open); const part = kind[1](el, deck); deck.parts.set(el, part); mark(part.keys(), deck.open()); part.fit();
    changes.observe(el, { attributes: true, childList: true, subtree: true, attributeFilter: ['data-open', 'data-heard', 'data-is'] });
  });
})();
