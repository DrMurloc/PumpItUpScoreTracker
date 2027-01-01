(() => {
  const states = new WeakMap(), hears = part => +(part.dataset.hears ?? 0), holds = part => part.dataset.holds ?? null;
  const of = part => states.get(part) ?? states.set(part, { told: hears(part), to: holds(part) }).get(part), tell = (part, name, detail) => part.dispatchEvent(new CustomEvent(name, { bubbles: true, detail }));
  const PARTS = {};
  const draw = (part, isMoved = false) => { for (const what in PARTS) if (part.matches(what)) PARTS[what](part, of(part).to, isMoved); };
  const set = (part, to, isMoved) => { const state = of(part); state.told++; state.to = to === null ? null : String(to); draw(part, isMoved); };
  const go = (part, to) => set(part, to, true), pick = (part, to, says, name = 'lightpicked') => { set(part, to); tell(part, name, { number: of(part).told, to: of(part).to, ...says }); };
  const settle = part => { const state = of(part), was = state.to; if (hears(part) >= state.told) Object.assign(state, { told: hears(part), to: holds(part) }); draw(part, state.to !== was); };
  const watch = (what, show, seen) => { PARTS[what] = show; PIU.arrives(what, part => { new MutationObserver(() => settle(part)).observe(part, { attributes: true, childList: true, subtree: true, attributeFilter: ['data-hears', 'data-holds', ...seen] }); draw(part); }); };
  const SOON = 300;
  PIU.afterADrop(() => {
    const unheard = [...document.querySelectorAll('[data-hears]')].map(part => [part, of(part).told]).filter(([part, told]) => hears(part) < told);
    setTimeout(() => { for (const [part, told] of unheard) if (of(part).told === told) { of(part).told = hears(part); settle(part); } }, SOON);
  });
  const write = (node, words) => { if (!node.firstChild) node.textContent = words; else if (node.firstChild.nodeValue !== words) node.firstChild.nodeValue = words; };
  PIU.lights = { watch, draw, set, go, pick, tell, write };
})();
(() => {
  const SLOP = 8;
  PIU.lights.strokes = (part, on, { takes, starts, slides, lifts, leaves, isUpright = () => false }) => {
    let hand = null; const letGo = () => { hand = null; }, leave = () => { if (!hand) return; letGo(); leaves(); };
    const take = () => { if (!hand || hand.isTaken) return; hand.isTaken = true; hand.on.setPointerCapture(hand.id); };
    PIU.arrives(part, el => el.addEventListener('touchmove', e => { if (hand?.isTaken) e.preventDefault(); }, { passive: false }));
    document.addEventListener('pointerdown', e => {
      const el = e.target.closest?.(on); if (!el || e.button || !e.isPrimary || !takes(el)) return;
      hand = { on: el, id: e.pointerId, isTouch: e.pointerType !== 'mouse', x: e.clientX, y: e.clientY }; starts(el, e);
    });
    document.addEventListener('pointermove', e => {
      if (e.pointerId !== hand?.id) return;
      if (!hand.isTaken) {
        const far = [Math.abs(e.clientX - hand.x), Math.abs(e.clientY - hand.y)], [along, across] = isUpright(hand.on) ? far.reverse() : far; if (hand.isTouch && across >= SLOP && across >= along) { leave(); return; }
        if (along < SLOP || hand.isTouch && across > along) return; take();
      }
      slides(hand.on, e);
    });
    document.addEventListener('pointerup', e => { if (e.pointerId !== hand?.id) return; const { on: el, isTaken = false } = hand; letGo(); lifts(el, e, isTaken); });
    document.addEventListener('pointercancel', e => { if (e.pointerId === hand?.id) leave(); });
    addEventListener('blur', leave);
    return { take, letGo };
  };
})();
(() => {
  const ROW = '.piu-statpicks', { watch, pick, write } = PIU.lights, sights = new WeakMap(), onIn = row => row.querySelector('[aria-pressed=true]');
  const sightOf = row => { const on = onIn(row); if (!on) return null; const at = row.getBoundingClientRect(), its = on.getBoundingClientRect(); return { on, wide: its.width, left: Math.max(0, at.left - its.left), right: Math.max(0, its.right - at.right) }; };
  const look = row => { sights.set(row, sightOf(row)); };
  const stay = row => {
    const was = sights.get(row), now = sightOf(row); if (was && now && was.on === now.on && was.left + was.right < was.wide) row.scrollLeft += now.right > was.right ? now.right - was.right : was.left < now.left ? was.left - now.left : 0;
    look(row);
  };
  watch(ROW, (part, to) => {
    const row = part.querySelector(':scope > ul'), buttons = [...row.querySelectorAll('button')];
    for (const b of buttons) b.setAttribute('aria-pressed', String(b.dataset.of === to)); part.toggleAttribute('data-earned', buttons.slice(1).some(b => b.dataset.of === to));
  }, []);
  PIU.arrives(`${ROW} > ul`, row => { look(row); row.addEventListener('scroll', () => look(row), { passive: true }); new MutationObserver(() => stay(row)).observe(row, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['data-none', 'hidden'] }); });
  document.addEventListener('click', e => {
    const b = e.target.closest?.(`${ROW} li > button`); if (!b) return; const part = b.closest(ROW);
    pick(part, b.getAttribute('aria-pressed') === 'true' ? part.querySelector('li > button').dataset.of : b.dataset.of); look(b.closest('ul'));
  });
  PIU.lights.stats = (part, all) => {
    for (const b of part.querySelectorAll('li > button')) {
      const now = all[b.dataset.of]; b.parentElement.hidden = !now; if (!now) continue;
      write(b.querySelector('b'), now.figure ?? ''); write(b.querySelector('span'), now.words); b.toggleAttribute('data-none', now.figure == null);
    }
  };
})();
(() => {
  const PART = '.piu-daybars', SIDEWAYS = 6, EACH_DAY = 240, EACH_DAY_CALMLY = 700, DAY = 864e5, { watch, set, pick, tell, write } = PIU.lights, plays = new WeakMap(), $ = (part, what) => part.querySelector(what);
  const saysOf = part => JSON.parse(part.dataset.says), lastOf = part => +$(part, 'input').max;
  const dayName = (part, ago, isLong) => {
    if (ago < 2) return saysOf(part)[2 + ago];
    const language = part.closest('[lang]')?.lang || 'en', isEnglish = language.startsWith('en'), size = isLong ? 'long' : 'short';
    const day = new Intl.DateTimeFormat(isEnglish ? 'en-GB' : language, { weekday: size, day: 'numeric', month: size, timeZone: 'UTC' }).format(Date.parse(part.dataset.today) - ago * DAY);
    return isEnglish ? day.replace(',', '').replace(/Sept$/, 'Sep') : day;
  };
  const begins = (part, words) => words[0].toLocaleUpperCase(part.closest('[lang]')?.lang || 'en') + words.slice(1);
  const name = part => { const by = $(part, '[data-play]'), isOn = plays.has(part), words = isOn ? by.dataset.pause : by.dataset.play; part.toggleAttribute('data-playing', isOn); by.setAttribute('aria-label', words); by.dataset.tip = words; };
  const stop = part => { if (!plays.has(part)) return; clearInterval(plays.get(part)); plays.delete(part); name(part); };
  watch(PART, (part, to, isMoved) => {
    if (isMoved) stop(part); const isNow = to === null, ago = +to, last = lastOf(part), slider = $(part, 'input'), words = JSON.parse(part.dataset.words)[last - ago], [now, nowAloud] = saysOf(part);
    slider.value = last - ago; part.toggleAttribute('data-now', isNow); part.querySelectorAll('.bars > i').forEach((bar, at) => bar.toggleAttribute('data-here', !isNow && at === last - ago));
    $(part, '.ends > span').hidden = !isNow; $(part, '.ends > button').hidden = isNow;
    write($(part, 'output'), isNow ? now : `${begins(part, dayName(part, ago))} · ${words}`); slider.setAttribute('aria-valuetext', isNow ? nowAloud : `${dayName(part, ago, true)}, ${words}`);
  }, ['data-words', 'data-says', 'data-today']);
  const says = part => tell(part, 'dayshown', { to: part.dataset.now === undefined ? String(lastOf(part) - $(part, 'input').value) : null }), step = (part, to) => { set(part, to); says(part); }, rest = (part, to) => { pick(part, to); says(part); };
  const play = part => {
    let ago = lastOf(part);
    plays.set(part, setInterval(() => { if (!part.isConnected) { stop(part); return; } ago--; if (ago < 0) stop(part); rest(part, ago < 0 ? null : ago); }, PIU.calm() ? EACH_DAY_CALMLY : EACH_DAY)); name(part); rest(part, ago);
  };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${PART} > .piu-iconbtn, ${PART} > .ends > button`), part = by?.closest(PART); if (!part) return;
    if (by.matches('[data-play]')) { if (plays.has(part)) stop(part); else play(part); return; }
    stop(part); rest(part, null); $(part, 'input').focus({ preventScroll: true });
  });

  let held = null;
  const under = (part, x) => { const { left, width } = $(part, '.track').getBoundingClientRect(), last = lastOf(part); return last - Math.max(0, Math.min(last, Math.floor((x - left) / width * (last + 1)))); };
  const grab = e => { held.isOn = true; stop(held.part); $(held.part, '.track').setPointerCapture(e.pointerId); $(held.part, 'input').focus({ preventScroll: true }); };
  const pull = e => { const ago = under(held.part, e.clientX); if (ago !== held.ago) { held.ago = ago; step(held.part, ago); } };
  document.addEventListener('pointerdown', e => {
    const part = e.target.closest?.(`${PART} > .track`)?.parentElement; if (!part || e.button || held?.part.isConnected && held.finger !== e.pointerId || $(part, 'input').dataset.waits !== undefined) return;
    held = { part, finger: e.pointerId, x: e.clientX, y: e.clientY, was: part.dataset.now === undefined ? lastOf(part) - $(part, 'input').value : null }; if (e.pointerType === 'mouse') { e.preventDefault(); grab(e); pull(e); }
  });
  document.addEventListener('pointermove', e => { if (held?.finger !== e.pointerId) return; const far = Math.abs(e.clientX - held.x); if (!held.isOn && (far < SIDEWAYS || far < Math.abs(e.clientY - held.y))) return; if (!held.isOn) grab(e); pull(e); });
  const drop = (e, isKept) => {
    if (held?.finger !== e.pointerId) return; if (isKept && !held.isOn) grab(e); if (isKept) pull(e);
    const { part, ago, was, isOn } = held; held = null; if (isKept) pick(part, ago); else if (isOn) rest(part, was);
  };
  document.addEventListener('pointerup', e => drop(e, true));
  document.addEventListener('pointercancel', e => drop(e, false));
  for (const [type, move] of [['input', step], ['change', pick]]) document.addEventListener(type, e => { const part = e.isTrusted && e.target.closest?.(PART); if (!part) return; stop(part); move(part, lastOf(part) - e.target.value); });

  Object.assign(PIU.lights, {
    dayName,
    days: (part, all, isEarned) => {
      const most = Math.max(1, ...all.map(({ count }) => count)); part.toggleAttribute('data-earned', isEarned); part.dataset.words = JSON.stringify(all.map(({ words }) => words));
      part.querySelectorAll('.bars > i').forEach((bar, at) => { bar.style.setProperty('--h', all[at].count / most); bar.toggleAttribute('data-none', !all[at].count); });
    }
  });
})();
(() => {
  document.addEventListener('click', e => { const bar = e.target.closest?.('.piu-askbar [data-not-now]')?.closest('.piu-askbar'); if (bar) void PIU.closeUp(bar); });
})();
(() => {
  const PAINTED = '.piu-facefield, .piu-lightdisc, .piu-lightmap', FULL = 6.283, TURN = 2.399963, sprites = new Map(); let mixes = null;
  const inksOf = part => { const its = getComputedStyle(part), ink = name => its.getPropertyValue(name).trim(); return { rest: ink('--hue-1'), week: ink(part.dataset.earned === undefined ? '--hue-3' : '--rarity-gold'), day: ink('--hue-6'), you: ink('--you'), line: ink('--mix-ink') }; };
  const glow = color => {
    if (sprites.has(color)) return sprites.get(color);
    const sprite = Object.assign(document.createElement('canvas'), { width: 64, height: 64 }), x = sprite.getContext('2d'), fades = x.createRadialGradient(32, 32, 0, 32, 32, 32);
    for (const [at, ink] of [[0, color], [.18, color], [1, 'transparent']]) fades.addColorStop(at, ink); x.globalAlpha = .55; x.fillStyle = fades; x.fillRect(0, 0, 64, 64); sprites.set(color, sprite); return sprite;
  };
  const fit = (canvas, wide, high) => {
    const by = Math.min(3, devicePixelRatio || 1), x = canvas.getContext('2d'); canvas.width = Math.round(wide * by); canvas.height = Math.round(high * by); canvas.style.width = `${wide}px`; canvas.style.height = `${high}px`;
    x.setTransform(by, 0, 0, by, 0, 0); return x;
  };
  const shine = (x, color, { x: across, y: down }, far, alpha) => { x.globalCompositeOperation = 'lighter'; x.globalAlpha = alpha; x.drawImage(glow(color), across - far, down - far, far * 2, far * 2); x.globalCompositeOperation = 'source-over'; x.globalAlpha = 1; };
  const round = (x, color, { x: across, y: down }, size) => { x.fillStyle = color; x.beginPath(); x.arc(across, down, size, 0, FULL); x.fill(); };
  const ring = (x, color, { x: across, y: down }, size, line) => { x.strokeStyle = color; x.lineWidth = line; x.beginPath(); x.arc(across, down, size, 0, FULL); x.stroke(); };
  const dot = (x, { light, size, shows = 1, tint, isYou, ...at }, ink) => {
    const lit = Math.min(1, light), day = Math.max(0, light - 1); if (shows <= .01) return;
    if (light < 1) { x.globalAlpha = .62 * shows * (1 - light * .6); round(x, tint ?? ink.rest, at, 1.15 * size); }
    if (light > 0) {
      shine(x, tint ?? ink.week, at, (4.5 + 6 * day) * size * (.7 + .3 * lit), lit * shows * (.55 + .35 * day)); x.globalAlpha = lit * shows; round(x, tint ?? ink.week, at, (1.35 + .5 * day) * size);
      if (day) { x.globalAlpha = day * shows; round(x, ink.day, at, 1.75 * size); }
    }
    if (isYou) { x.globalAlpha = Math.max(.9, shows); round(x, ink.you, at, 2.1 * size); ring(x, ink.you, at, 4.4 * size, 1.25); }
    x.globalAlpha = 1;
  };
  const yoursOf = lights => lights >> 2, spread = i => { const far = .56 * Math.sqrt(i + .4); return [Math.cos(i * TURN) * far, Math.sin(i * TURN) * far]; };
  PIU.arrives(PAINTED, () => {
    if (mixes) return; mixes = new MutationObserver(() => document.querySelectorAll(PAINTED).forEach(part => PIU.lights.draw(part)));
    mixes.observe(document, { subtree: true, attributes: true, attributeFilter: ['data-mix'] });
  });
  Object.assign(PIU.lights, { inksOf, fit, shine, ring, dot, spread, yoursOf });
})();
(() => {
  const FIELD = '.piu-facefield', FACE = `${FIELD} li > button`, WIDE = 560, NEAR = 40, { watch, draw, pick, inksOf, fit, shine, ring, dot } = PIU.lights, lays = new WeakMap();
  const place = (all, wide, high, by) => {
    const flat = Math.min(3.4, wide / high), spots = []; let turn = 0, was = -1;
    for (const each of all) {
      const r = each.r * by, gap = each.isFace ? 3.5 : 2.4; if (r !== was) { turn = 0; was = r; } let isPlaced = false;
      for (; turn < 900; turn += .32 / (1 + turn * .012)) {
        const far = 1.15 * turn * Math.max(.5, r / 14), x = wide / 2 + Math.cos(turn) * far * Math.sqrt(flat), y = high / 2 + Math.sin(turn) * far / Math.sqrt(flat) * 1.1;
        if (x < r + 3 || x > wide - r - 3 || y < r + 4 || y > high - r - 4) { if (far / Math.sqrt(flat) > high && far > wide) break; continue; }
        if (spots.every(spot => (spot.x - x) ** 2 + (spot.y - y) ** 2 >= (spot.r + r + gap) ** 2)) { spots.push({ ...each, r, x, y }); isPlaced = true; break; }
      }
      if (!isPlaced) return null;
    }
    return spots;
  };
  const pack = (all, wide, high) => { for (let by = all.length > 60 ? 1.5 : 1.9; by > .25; by *= .95) { const spots = place(all, wide, high, by); if (spots) return spots; } return place(all, wide, high, .2) ?? []; };
  const inRows = (all, wide, isWide) => {
    const r = isWide ? 24 : 21, room = r * 2 + 10, each = Math.min(all.length, Math.floor((wide - 24) / room)), lines = Math.ceil(all.length / each);
    return { high: lines * room + 14, spots: all.map((one, i) => { const line = Math.floor(i / each), here = line === lines - 1 ? all.length - line * each : each; return { ...one, r, x: (isWide ? r + 6 : wide / 2 - (here - 1) * room / 2) + i % each * room, y: r + 7 + line * room }; }) };
  };
  const lay = part => {
    const buttons = [...part.querySelectorAll('li > button')], { played } = part.dataset, wide = part.clientWidth, key = `${wide} ${played} ${buttons.length}`, was = lays.get(part); if (was?.key === key) return was;
    const isWide = wide > WIDE, faces = new Set(buttons.map(b => +b.dataset.at)), isQuiet = part.dataset.quiet !== undefined, most = isWide ? 34 : 23;
    const all = [...played].map((light, at) => ({ at, isFace: faces.has(at), r: light === '2' ? 23 : light === '1' ? 17 : faces.has(at) ? 13 : 3.6 })).sort((a, b) => b.r - a.r);
    const need = all.reduce((sum, { r }) => sum + (r + 2) ** 2 * 3.14, 0), high = Math.round(Math.max(isWide ? 190 : 132, Math.min(isWide ? 300 : 206, need * (isWide ? 2.1 : 1.6) / wide)));
    const laid = { key, wide, ...isQuiet ? inRows(all, wide, isWide) : { high, spots: pack(all, wide, high).map(spot => ({ ...spot, r: Math.min(spot.r, spot.isFace ? most : 5) })) } };
    part.querySelector('ul').style.height = `${laid.high}px`; const spotAt = new Map(laid.spots.map(spot => [spot.at, spot]));
    for (const b of buttons) {
      const spot = spotAt.get(+b.dataset.at), li = b.parentElement; li.hidden = !spot; if (!spot) continue;
      li.style.left = `${spot.x}px`; li.style.top = `${spot.y}px`; for (const [name, size] of [['--dx', wide / 2 - spot.x], ['--dy', laid.high / 2 - spot.y]]) li.style.setProperty(name, `${size.toFixed(1)}px`);
    }
    lays.set(part, laid); return laid;
  };
  const show = (part, to) => {
    part.querySelectorAll('li > button').forEach(b => { if (b.dataset.at === to) b.setAttribute('aria-current', 'true'); else b.removeAttribute('aria-current'); });
    if (part.dataset.lines !== undefined || !part.clientWidth) return;
    const { wide, high, spots } = lay(part), { lights, you } = part.dataset, ink = inksOf(part), x = fit(part.querySelector('canvas'), wide, high), lit = spots.filter(({ at }) => lights[at] !== '0').length;
    if (lit) { x.save(); x.translate(wide / 2, high / 2); x.scale(wide / high, 1); shine(x, ink.week, { x: 0, y: 0 }, high * .55, Math.min(.5, .16 + lit / spots.length * .5)); x.restore(); }
    for (const spot of spots) {
      const light = +lights[spot.at]; if (!spot.isFace) { dot(x, { x: spot.x, y: spot.y, light, size: Math.max(1.1, spot.r / 2), isYou: String(spot.at) === you }, ink); if (String(spot.at) === to) ring(x, ink.day, spot, spot.r + 5, 1.5); }
      else if (light) shine(x, ink.week, spot, spot.r * (light > 1 ? 1.75 : 1.4), light > 1 ? .85 : .4);
    }
  };
  watch(FIELD, show, ['data-played', 'data-lights', 'data-you', 'data-earned', 'data-lines']);

  let sizes = null;
  PIU.arrives(FIELD, part => { sizes ??= new ResizeObserver(all => requestAnimationFrame(() => all.forEach(({ target }) => { if (target.isConnected) draw(target); }))); sizes.observe(part); });

  document.addEventListener('click', e => {
    const part = e.target.closest?.(FIELD); if (!part) return; const b = e.target.closest('button'); if (b) { pick(part, b.dataset.at); return; } const laid = lays.get(part); if (part.dataset.lines !== undefined || !laid || part.closest('[data-offline]') && !part.closest('[data-local]')) return;
    const { left, top } = part.getBoundingClientRect(), far = ({ x, y }) => Math.hypot(x - e.clientX + left, y - e.clientY + top), nearest = laid.spots.reduce((a, b) => far(b) - b.r < far(a) - a.r ? b : a); if (far(nearest) <= NEAR) pick(part, nearest.at);
  });
  document.addEventListener('keydown', e => {
    const by = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key], from = by && e.target.closest?.(FACE); if (!from) return;
    const part = from.closest(FIELD), all = [...part.querySelectorAll('li > button')], to = all[all.indexOf(from) + by]; if (!to) return;
    e.preventDefault(); all.forEach(b => { b.tabIndex = b === to ? 0 : -1; }); to.focus(); if (to.dataset.lately !== undefined && to.dataset.waits === undefined) pick(part, to.dataset.at);
  });
})();
(() => {
  const DISC = '.piu-lightdisc', FEW = 5, FULL = 6.283, { watch, inksOf, fit, shine, dot, spread, yoursOf } = PIU.lights;
  watch(DISC, disc => {
    const [size, lights, bright, lit] = ['size', 'lights', 'bright', 'lit'].map(name => +disc.dataset[name]), x = fit(disc, size, size), ink = inksOf(disc), mid = size / 2, isOn = bright + lit;
    const pitch = Math.min(size * .3, (size - 7) / (1.12 * Math.sqrt(Math.max(1, lights)))), r = Math.min(3, Math.max(.8, pitch * .3)), isRing = lights > 1 && lights <= FEW, yours = disc.dataset.you === undefined || !lights ? -1 : yoursOf(lights);
    if (isOn) shine(x, ink.week, { x: mid, y: mid }, mid, .2 * Math.min(1, .45 + isOn / lights));
    const spot = i => { const turn = i / lights * FULL - FULL / 4, [across, down] = isRing ? [Math.cos(turn) * size * .2, Math.sin(turn) * size * .2] : lights === 1 ? [0, 0] : spread(i).map(far => far * pitch); return { x: mid + across, y: mid + down }; };
    for (let i = lights - 1; i >= 0; i--) if (i !== yours) dot(x, { ...spot(i), light: i < bright ? 2 : i < isOn ? 1 : 0, size: r }, ink);
    if (yours >= 0) dot(x, { ...spot(yours), light: 0, size: Math.max(.75, r * .8), isYou: true }, ink);
  }, ['data-size', 'data-lights', 'data-bright', 'data-lit', 'data-earned', 'data-you']);
})();
(() => {
  const asked = new Set();
  PIU.arrives('[data-script]', ({ dataset: { script } }) => { if (asked.has(script)) return; asked.add(script); document.head.append(Object.assign(document.createElement('script'), { src: script })); });
  Object.assign(PIU.lights, {
    places: (map, all, isEarned, isOnADay) => {
      const buttons = new Map([...map.querySelectorAll('[data-of]')].map(b => [b.dataset.of, b])); map.toggleAttribute('data-earned', isEarned); map.toggleAttribute('data-day', isOnADay);
      map.querySelectorAll('.piu-lightdisc').forEach(disc => disc.toggleAttribute('data-earned', isEarned));
      all.forEach(({ of, figure, words, bright = 0, lit = 0 }, at) => {
        const b = buttons.get(of); if (!b) return; Object.assign(b.dataset, { figure: figure ?? '', said: words }); Object.assign((b.querySelector('.piu-lightdisc') ?? b).dataset, { bright, lit }); if (b.matches('.row > :not(.globe) > *')) b.parentElement.style.order = at;
      });
    },
    face: (map, of, face) => { const spot = map.querySelector(':scope > .face'); spot.replaceChildren(...face ? [face.cloneNode(true)] : []); spot.dataset.by = face ? of : ''; }
  });
})();
