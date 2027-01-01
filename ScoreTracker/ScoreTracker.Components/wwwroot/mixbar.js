(() => {
  const BAR = '.piu-mixbar', STRIP = `${BAR} .strip`, YOU = 'You', RESTS = 130, HOLDS = 450, A_TICK = 4, LEAST = .3, { watch, pick, write, strokes } = PIU.lights;
  const $ = (what, within) => within.querySelector(what), all = (what, within) => [...within.querySelectorAll(what)], boxOf = el => el.getBoundingClientRect(), is = (el, mark) => mark in el.dataset;
  const barAt = el => el.closest(BAR), stopsOf = bar => all('.stop', bar), isAsleep = bar => bar.closest('[data-offline]') && !bar.closest('[data-local]');
  const read = (bar, name) => getComputedStyle($('.in', bar)).getPropertyValue(name).trim(), shapeOf = bar => read(bar, '--shape'), put = (sentence, ...values) => values.reduce((words, value, at) => words.replace(`{${at}}`, value), sentence);

  const states = new WeakMap(), of = bar => states.get(bar) ?? states.set(bar, { to: bar.dataset.holds, walk: null }).get(bar), isYou = bar => of(bar).to.split(' ').includes(YOU);
  const onIn = bar => { const names = new Set(of(bar).to.split(' ')); return stopsOf(bar).flatMap((stop, at) => names.has(stop.dataset.stop) ? [at] : []); };
  const codesOf = (bar, on, you = isYou(bar)) => { const stops = stopsOf(bar); return [...you ? [YOU] : [], ...on.map(at => stops[at].dataset.stop)].join(' '); };
  const stretch = (a, b) => Array.from({ length: Math.abs(a - b) + 1 }, (_, at) => Math.min(a, b) + at), runsOf = on => { const runs = []; for (const at of on) if (runs.at(-1)?.[1] === at - 1) runs.at(-1)[1] = at; else runs.push([at, at]); return runs; };
  const lastOfTheLine = stops => stops.findIndex(stop => is(stop, 'beside')) - 1, onItsSide = (stops, from, to) => { const last = lastOfTheLine(stops); return from > last ? Math.min(stops.length - 1, Math.max(last + 1, to)) : Math.max(0, Math.min(last, to)); };

  let held = null;
  const nameOf = (bar, on) => {
    const stops = stopsOf(bar), [first, last] = [on[0], on.at(-1)], family = all('.fam', bar).find(fam => +fam.dataset.first === first && +fam.dataset.last === last);
    return first === last ? stops[first].dataset.short : family?.textContent ?? put($('.way', bar).dataset.span, stops[first].dataset.short, stops[last].dataset.short);
  };
  const sayOf = (stop, words, isYours) => { const [before, after] = words.split('{0}'); return after === undefined ? [words, '', ''] : [before, $(isYours ? '.p' : '.n', stop).textContent, after]; }, tell = (to, parts) => parts.forEach((words, at) => write(to.children[at], words));
  const span = (el, stops, [first, last]) => {
    for (const [x, w] of [['--x', '--w'], ['--wide-x', '--wide-w']]) { const at = (stop, name) => parseFloat(stop.style.getPropertyValue(name)), from = at(stops[first], x); el.style.setProperty(x, `${from}%`); el.style.setProperty(w, `${at(stops[last], x) + at(stops[last], w) - from}%`); }
  };

  const show = bar => {
    const { to } = of(bar), stops = stopsOf(bar), isHeld = held?.bar === bar, on = isHeld ? held.on : onIn(bar), lit = new Set(on), runs = runsOf(on), you = isYou(bar), strip = $('.strip', bar), isHome = on.length === 1 && is(stops[on[0]], 'home'), isAhead = isHeld || to !== bar.dataset.holds;
    for (const row of [stops, all('.near > div > span', bar)]) row.forEach((stop, at) => stop.toggleAttribute('data-on', lit.has(at)));
    for (const [mark, holds] of Object.entries({ ahead: isAhead, you, home: isHome, all: on.length === stops.length, pulls: runs.length === 1, 'by-hand': isHeld && !held.byKeys })) bar.toggleAttribute(`data-${mark}`, holds);
    all('.win', bar).forEach((win, at) => { win.hidden = !runs[at]; if (runs[at]) span(win, stops, runs[at]); });
    for (const fam of all('.fam', bar)) fam.toggleAttribute('data-on', !isHome && runs.length === 1 && +fam.dataset.first === on[0] && +fam.dataset.last === on.at(-1));
    $('.you', bar)?.setAttribute('aria-pressed', String(you)); strip.setAttribute('aria-valuenow', on.at(-1)); strip.setAttribute('aria-valuetext', isAhead ? aloud(bar, on, you) : strip.dataset.rests);
    if (isAhead) showWords(bar, on, you); if (isHeld && !held.byKeys) showGlass(bar, on, you); fit(bar);
  };
  const aloud = (bar, on, you) => { const stop = stopsOf(bar)[on[0]]; return on.length > 1 ? nameOf(bar, on) : [stop.dataset.short, sayOf(stop, you ? stop.dataset.yours : stop.dataset.plain, you).join('')].filter(Boolean).join(', '); };
  const showWords = (bar, on, you) => {
    const way = $('.way', bar), stops = stopsOf(bar), stop = stops[on[0]], isOne = on.length === 1, isWide = shapeOf(bar) === 'wide', played = on.filter(at => is(stops[at], 'played')).length;
    write(way.firstElementChild, isOne && isWide ? stop.dataset.name : nameOf(bar, on));
    tell(way.lastElementChild, isOne ? you || is(stop, 'none') ? sayOf(stop, isWide ? stop.dataset.yours : stop.dataset.brief, true) : ['', '', ''] : you ? [played ? put(way.dataset.played, played, on.length) : way.dataset.unplayed, '', ''] : ['', '', '']);
  };
  const showGlass = (bar, on, you) => {
    const glass = $('.glass', bar), stop = stopsOf(bar)[held.at], isOne = on.length === 1, { slides, pulls } = $('em', glass).dataset;
    write(glass.firstElementChild, isOne ? stop.dataset.name : nameOf(bar, on)); tell($('.says', glass), isOne ? sayOf(stop, you ? stop.dataset.yours : stop.dataset.plain, you) : [put(glass.dataset.many, on.length), '', '']);
    write($('em', glass), !isOne ? '' : held.anchor !== null ? pulls : held.hasMoved ? '' : slides); $('.near > div', glass).style.setProperty('--at', held.at);
  };
  const fit = bar => {
    const strip = $('.strip', bar), sky = boxOf($('.sky', bar)), box = boxOf(strip), shape = shapeOf(bar), isRail = shape === 'rail', by = box.height / strip.offsetHeight || 1, high = parseFloat(read(bar, '--room')) * by, tall = bar.dataset.tall.split(' ').map(Number);
    const free = isRail ? box.right - sky.right - 4 * by : box.height - (sky.bottom - box.top) - parseFloat(read(bar, '--kept')) * by, under = stopsOf(bar).map(stop => { const at = boxOf(stop); return isRail ? at.top < sky.bottom && at.bottom > sky.top : at.left < sky.right + 2; });
    $('.in', bar).style.setProperty('--fits', sky.width ? Math.min(1, Math.max(LEAST, free / Math.max(1, ...tall.map((each, at) => under[at] ? each * high : 0)))).toFixed(3) : 1);
  };

  const say = (bar, to, isResting) => pick(bar, to, { isResting }, 'mixeslooked');
  const rest = () => { clearTimeout(held.rests); held.rests = setTimeout(tellRest, RESTS); }, tellRest = () => { const { bar, on } = held, to = codesOf(bar, on); if (to === of(bar).to) return; held.isTold = true; say(bar, to, true); };
  const look = on => { if (on.join() === held.on.join()) return; held.on = on; if (held.isSure) rest(); show(held.bar); };
  const end = isKept => {
    if (!held) return; const { bar, on, isTold } = held, to = codesOf(bar, on); clearTimeout(held.rests); clearTimeout(held.waits); held = null;
    if (isTold || isKept && to !== of(bar).to) say(bar, to, false); else show(bar);
  };
  const tick = ({ pointerType }) => { if (pointerType === 'touch' && !PIU.calm()) navigator.vibrate?.(A_TICK); };

  const under = (strip, { clientX, clientY }) => {
    const bar = barAt(strip), { left, width, bottom, height } = boxOf(strip), shape = shapeOf(bar), at = (shape === 'rail' ? (bottom - clientY) / height : (clientX - left) / width) * 100, [x, w] = shape === 'wide' ? ['--wide-x', '--wide-w'] : ['--x', '--w'];
    const far = stopsOf(bar).map(({ style }) => { const from = parseFloat(style.getPropertyValue(x)), to = from + parseFloat(style.getPropertyValue(w)); return Math.max(from - at, at - to, 0); }); return far.indexOf(Math.min(...far));
  };
  const hold = e => { Object.assign(held, { anchor: held.at, isHeld: true, isSure: true }); hand.take(); tick(e); show(held.bar); tellRest(); };
  const hand = strokes(BAR, STRIP, {
    isUpright: strip => shapeOf(barAt(strip)) === 'rail',
    takes: strip => !held && !isAsleep(barAt(strip)),
    starts: (strip, e) => {
      const bar = barAt(strip), on = onIn(bar), isMouse = e.pointerType === 'mouse', isWide = shapeOf(bar) === 'wide', grip = is(bar, 'pulls') && (isWide || on.length > 1) && e.target.closest('.grip')?.dataset.end, at = !grip ? under(strip, e) : grip === 'first' ? on[0] : on.at(-1);
      held = { bar, on: grip ? on : [at], at, anchor: !grip ? null : grip === 'first' ? on.at(-1) : on[0], isPulled: !!grip, isSure: isMouse, since: e.timeStamp }; tick(e); show(bar); if (isMouse) rest();
      if (!grip && !(isMouse && isWide)) held.waits = setTimeout(hold, HOLDS, e);
    },
    slides: (strip, e) => {
      clearTimeout(held.waits); if (held.isHeld && !held.hasMoved && e.timeStamp - held.since < HOLDS) held.anchor = null; const isFirst = !held.hasMoved; Object.assign(held, { hasMoved: true, isSure: true }); if (isFirst) { show(held.bar); rest(); }
      const { bar, anchor } = held, to = under(strip, e), at = anchor === null ? to : onItsSide(stopsOf(bar), anchor, to); if (at === held.at) return; held.at = at; tick(e); look(stretch(anchor ?? at, at));
    },
    lifts: (strip, e) => { if (held.isPulled && !held.hasMoved) held.on = [under(strip, e)]; end(true); },
    leaves: () => end(false)
  });
  document.addEventListener('mousedown', e => { const strip = !e.button && e.target.closest?.(STRIP); if (strip) { e.preventDefault(); strip.focus({ preventScroll: true }); } });
  document.addEventListener('contextmenu', e => { if (held && e.target.closest?.(STRIP)) e.preventDefault(); });

  const walked = (bar, by, isSpan) => {
    const stops = stopsOf(bar), on = held?.on ?? onIn(bar), state = of(bar);
    if (!isSpan) { let at = on.length === 1 ? on[0] + by : by > 0 ? on.at(-1) : on[0]; while (stops[at] && is(stops[at], 'none')) at += by; return stops[at] ? [at] : on; }
    const last = lastOfTheLine(stops), isOnBoth = on[0] <= last && on.at(-1) > last, [first, end] = isOnBoth ? [0, last] : [on[0], on.at(-1)], { anchor, at } = state.walk?.on === on.join() ? state.walk : by > 0 || isOnBoth ? { anchor: first, at: end } : { anchor: end, at: first };
    const to = onItsSide(stops, anchor, at + by), now = stretch(anchor, to); state.walk = { anchor, at: to, on: now.join() }; return now;
  };
  const KEYS = { ArrowRight: 1, ArrowUp: 1, ArrowLeft: -1, ArrowDown: -1 };
  document.addEventListener('keydown', e => {
    const bar = e.target.matches?.(STRIP) && barAt(e.target); if (!bar || e.ctrlKey || e.metaKey || e.altKey || isAsleep(bar) || held && !held.byKeys) return;
    const by = KEYS[e.key], stops = stopsOf(bar), on = by ? walked(bar, by, e.shiftKey) : e.key === 'Home' ? [0] : e.key === 'End' ? [lastOfTheLine(stops)] : e.key === 'Escape' ? [stops.findIndex(stop => is(stop, 'home'))] : null; if (!on) return;
    e.preventDefault(); held ??= { bar, on: onIn(bar), byKeys: true, isSure: true }; look(on);
  });
  document.addEventListener('keyup', e => { if (held?.byKeys && e.key !== 'Shift') end(true); });
  document.addEventListener('focusout', () => { if (held?.byKeys) end(true); });
  document.addEventListener('click', e => {
    const bar = e.target.closest?.(BAR), fam = e.target.closest?.(`${BAR} .fam`), you = e.target.closest?.(`${BAR} .you`); if (!fam && !you || held || isAsleep(bar)) return;
    const to = fam ? codesOf(bar, stretch(+fam.dataset.first, +fam.dataset.last)) : codesOf(bar, onIn(bar), !isYou(bar)); if (to !== of(bar).to) say(bar, to, false);
  });

  const resized = new ResizeObserver(seen => new Set(seen.map(({ target }) => barAt(target)).filter(Boolean)).forEach(fit));
  PIU.arrives(`:is(${STRIP}, ${BAR} .sky)`, part => resized.observe(part));
  watch(BAR, (bar, to) => { of(bar).to = to; show(bar); }, ['data-tall']);
})();
