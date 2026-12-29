(() => {
  const MAP = '.piu-levelmap', PLAYERS = 'coop', ROWS = ['s', 'd', PLAYERS], { watch, pick, tell, write } = PIU.lights;
  const $ = (what, within) => within.querySelector(what), all = (what, within) => [...within.querySelectorAll(what)], boxOf = el => el.getBoundingClientRect(), is = (map, mark) => mark in map.dataset;
  const levelOf = code => +code.replace(/^\D+/, ''), rowOf = code => code.startsWith(PLAYERS) ? PLAYERS : code[0] === 's' ? 's' : 'd';
  const foldersIn = within => all('[data-folder]', within).map(col => ({ code: col.dataset.folder, row: rowOf(col.dataset.folder), level: levelOf(col.dataset.folder), col, bar: $(':scope > .bar', col) }));
  const folderAt = (map, code) => foldersIn(map).find(folder => folder.code === code), mapAt = el => el.closest?.(MAP), isAsleep = map => map.closest('[data-offline]') && !map.closest('[data-local]');

  const states = new WeakMap(), of = map => states.get(map) ?? states.set(map, { to: map.dataset.holds, view: null, sizes: '', at: null, pressed: null, anchor: null }).get(map);
  const litOf = map => { const { to } = of(map); return to ? new Set(to.split(' ')) : new Set(foldersIn(map).map(({ code }) => code)); };
  const isFresh = map => { const { to } = of(map); return !to || is(map, 'suggested') && to === map.dataset.holds; }, chosen = map => of(map).to ? litOf(map) : new Set();
  const inOrder = (map, codes) => { const those = new Set(codes); return foldersIn(map).map(({ code }) => code).filter(code => those.has(code)); };
  const beside = (map, row, codes) => inOrder(map, [...isFresh(map) ? [] : [...chosen(map)].filter(code => rowOf(code) !== row), ...codes]);
  const take = (map, codes) => { if (codes.length) pick(map, inOrder(map, codes).join(' '), {}, 'levelspicked'); };

  const put = (sentence, ...values) => values.reduce((words, value, at) => words.replace(`{${at}}`, value), sentence), figure = (map, number) => number.toLocaleString(map.closest('[lang]')?.lang || 'en', { useGrouping: 'always' });
  const draws = (within, at, { row, bar }) => {
    const picture = all('img', within)[at], instead = all('[data-instead]', within)[at]; if (picture.getAttribute('src') !== bar.dataset.pic) picture.src = bar.dataset.pic;
    instead.dataset.none = row; write(instead.firstElementChild, row === PLAYERS ? `×${bar.dataset.name}` : bar.dataset.name);
  };

  let stroke = null, isSpent = false; const FEWEST_SPREAD = 2, MOST_CARDS = 30;
  const strokeOn = map => stroke?.live && stroke.map === map && stroke.codes ? stroke : null, shown = map => { const on = strokeOn(map); return on ? new Set(beside(map, on.lane.dataset.row, on.codes)) : litOf(map); };
  const show = map => {
    const lit = shown(map), folders = foldersIn(map), on = folders.filter(({ code }) => lit.has(code)), places = new Set(on.map(({ row, level }) => `${row}${level}`)), isAskedFor = of(map).to || strokeOn(map), rows = ROWS.filter(row => on.some(folder => folder.row === row));
    const stop = folders.find(({ code }) => code === of(map).at) ?? on[0] ?? folders[0];
    for (const { code, bar } of folders) { bar.setAttribute('aria-pressed', String(lit.has(code))); bar.tabIndex = code === stop.code ? 0 : -1; }
    for (const button of all('.spread > button', map)) button.disabled = !isAskedFor || on.length < FEWEST_SPREAD || on.length > MOST_CARDS;
    for (const name of all('.name', map)) name.setAttribute('aria-pressed', String(rows.includes(name.dataset.row)));
    for (const cell of all('.spine > span', map)) for (const row of ROWS) cell.toggleAttribute(`data-${row}`, places.has(`${row}${row === PLAYERS ? cell.dataset.players : cell.dataset.level}`));
    map.dataset.rows = rows.join(' '); showCount(map, on.reduce((sum, { bar }) => sum + +bar.dataset.left, 0)); showArrows(map, lit); showOthers(map, lit);
  };
  const showCount = (map, charts) => { const count = $('.count', map), [before, after] = (charts === 1 ? count.dataset.one : count.dataset.many).split('{0}'); [before, figure(map, charts), after].forEach((words, at) => write(count.children[at], words)); };
  const showArrows = (map, lit) => {
    const { view } = of(map); if (!view) return; const { first, last } = view, out = [...lit].filter(code => rowOf(code) !== PLAYERS), highest = +map.style.getPropertyValue('--levels');
    const tells = (arrow, isEnd, those) => { if (!arrow) return; arrow.disabled = isEnd; arrow.dataset.lit = [...new Set(those.map(rowOf))].join(' '); };
    tells($('[data-go="-4"]', map), first <= 1, out.filter(code => levelOf(code) < first)); tells($('[data-go="4"]', map), last >= highest, out.filter(code => levelOf(code) > last));
  };
  const showOthers = (map, lit) => {
    const { view } = of(map), numbers = all('.other', map); if (!view || !numbers.length) return;
    const taken = [], under = new Set(), ownOf = number => number.dataset.levels.split(' ').filter(code => !lit.has(code) && (rowOf(code) === PLAYERS || levelOf(code) >= view.first && levelOf(code) <= view.last) && folderAt(map, code));
    for (const group of new Set(numbers.map(number => number.dataset.group))) {
      const [best, ...rest] = numbers.filter(number => number.dataset.group === group).map(number => ({ number, own: ownOf(number) })).sort((a, b) => b.own.length - a.own.length); for (const { number } of rest) number.hidden = true;
      const { number, own } = best; number.hidden = !own.length; if (!own.length) continue;
      const row = rowOf(own[0]), lane = number.parentElement, low = levelOf(own[Math.floor((own.length - 1) / 2)]), high = levelOf(own[Math.ceil((own.length - 1) / 2)]), isTaken = at => taken.some(each => each.row === row && Math.abs(each.at - at) < 1); let at = high - low === 1 ? low + .5 : low;
      while (isTaken(at)) at++; taken.push({ row, at });
      const beneath = foldersIn(lane).filter(({ level }) => Math.abs(level - at) < 1); for (const { col } of beneath) under.add(col);
      number.style.setProperty('--at', (at - lane.dataset.first + .5) / all('.col', lane).length); number.style.setProperty('--tall', Math.max(0, ...beneath.map(({ col }) => +col.style.getPropertyValue('--tall'))));
    }
    for (const { col } of foldersIn(map)) col.toggleAttribute('data-under', under.has(col));
  };

  const measure = map => {
    const strip = $('.strip', map); if (!strip) return; const lanes = strip.firstElementChild, wide = lanes.offsetWidth / +map.style.getPropertyValue('--levels') || 1, first = Math.round(strip.scrollLeft / wide) + 1, room = Math.round(strip.clientWidth / wide);
    of(map).view = { first, room, last: first + room - 1, wide, isWhole: getComputedStyle(strip).overflowX === 'visible' };
  };
  const showView = map => { const lit = shown(map); showArrows(map, lit); showOthers(map, lit); }, look = (...maps) => { maps.forEach(measure); maps.forEach(showView); };
  const turn = (map, toPlayers) => { if (toPlayers) map.dataset.show = PLAYERS; else delete map.dataset.show; hush(map); };
  const goTo = (map, first, isSmooth) => { const { view } = of(map); $('.strip', map)?.scrollTo({ left: Math.round((first - 1) * view.wide), behavior: isSmooth && !PIU.calm() ? 'smooth' : 'instant' }); };
  const goBeside = (map, first, isSmooth) => goTo(map, Math.max(1, Math.min(+map.style.getPropertyValue('--levels') + 1 - of(map).view.room, first)), isSmooth);
  const follow = (map, { always = false, isSmooth = true, turning = true } = {}) => {
    const { view } = of(map), lit = [...litOf(map)], levels = lit.filter(code => rowOf(code) !== PLAYERS).map(levelOf); if (turning && lit.length) turn(map, !levels.length); if (!view || !levels.length) return;
    const [low, high] = [Math.min(...levels), Math.max(...levels)], wide = high - low + 1; if (!always && low >= view.first && high <= view.last) return;
    goBeside(map, wide > view.room ? low : low - Math.floor((view.room - wide) / 2), isSmooth);
  };
  const resized = new ResizeObserver(seen => {
    const changed = [...new Set(seen.map(({ target }) => mapAt(target)).filter(Boolean))].map(map => { const strip = $('.strip', map); return { map, isNew: !of(map).view, sizes: `${strip.clientWidth} ${strip.firstElementChild.offsetWidth}` }; }).filter(({ map, sizes }) => sizes !== of(map).sizes);
    for (const { map, sizes } of changed) of(map).sizes = sizes; look(...changed.map(({ map }) => map));
    for (const { map, isNew } of changed) if (!strokeOn(map)) follow(map, { always: true, isSmooth: false, turning: isNew || is(map, 'slim') });
  });
  PIU.arrives(`${MAP} .strip`, strip => { resized.observe(strip); resized.observe(strip.firstElementChild); });
  let due = 0; const scrolled = new Set();
  document.addEventListener('scroll', e => {
    const map = e.target.matches?.(`${MAP} .strip`) && mapAt(e.target); if (!map) return; scrolled.add(map);
    due ||= requestAnimationFrame(() => { due = 0; look(...scrolled); scrolled.forEach(hush); scrolled.clear(); });
  }, { capture: true, passive: true });

  const SLOP = 8, CREEP = 180;
  PIU.arrives(MAP, map => map.addEventListener('touchmove', e => { if (stroke?.isSideways) e.preventDefault(); }, { passive: false }));
  const levelAt = (lane, x) => {
    const seen = boxOf(lane.closest('.strip') ?? lane), box = boxOf(lane), many = all('.col', lane).length, at = Math.floor((Math.min(seen.right - 1, Math.max(seen.left + 1, x)) - box.left) / (box.width / many));
    return Math.min(many - 1, Math.max(0, at)) + +lane.dataset.first;
  };
  const between = (lane, a, b) => foldersIn(lane).filter(({ level }) => level >= Math.min(a, b) && level <= Math.max(a, b)).map(({ code }) => code);
  const begin = (more, how) => { stroke = { ...stroke, ...more, how, live: true, codes: null }; stroke.map.dataset.painting = stroke.lane.dataset.row; hush(stroke.map); if (how === 'stroke') stroke.creeps = setInterval(creep, CREEP); };
  const paint = codes => {
    const { map, lane } = stroke; if (stroke.codes?.join() === codes.join()) return;
    stroke.codes = codes; showReading(map, lane, codes); show(map);
  };
  const paintTo = x => { stroke.x = x; paint(between(stroke.lane, stroke.from, levelAt(stroke.lane, x))); };
  const showReading = (map, lane, codes) => {
    const reading = $('.reading', map), ends = $('.ends', reading), [first, last] = [codes[0], codes.at(-1)].map(code => code && folderAt(map, code)), isOne = first === last || codes.length === 1; ends.hidden = !first; ends.toggleAttribute('data-one', isOne);
    if (first) [first, last].forEach((folder, at) => draws(ends, at, folder)); const { span, players, alone, none } = reading.dataset, { row, name } = lane.dataset, says = first && [first.bar.dataset.name, last.bar.dataset.name];
    write(reading.lastElementChild, !first ? put(none, name) : row === PLAYERS ? put(isOne ? alone : players, ...says) : isOne ? says[0] : put(span, ...says));
  };
  const pastTheEnd = (lane, x) => {
    const strip = lane.closest('.strip'); if (!strip) return 0; const { left, right } = boxOf(strip), more = strip.scrollWidth - strip.clientWidth - strip.scrollLeft;
    return x < left && strip.scrollLeft > 1 ? -1 : x > right && more > 1 ? 1 : 0;
  };
  const creep = () => { const way = pastTheEnd(stroke.lane, stroke.x); if (!way) return; stroke.lane.closest('.strip').scrollBy({ left: way * of(stroke.map).view.wide, behavior: 'instant' }); paintTo(stroke.x); };
  const end = isKept => {
    const was = stroke; stroke = null; if (!was?.live) return; clearInterval(was.creeps); delete was.map.dataset.painting; isSpent = was.how === 'stroke';
    if (isKept && was.codes?.length) take(was.map, beside(was.map, was.lane.dataset.row, was.codes)); else show(was.map);
  };
  document.addEventListener('pointerdown', e => {
    isSpent = false; const lane = e.target.closest?.(`${MAP} .lane`); if (!lane || e.button || !e.isPrimary || stroke?.live || isAsleep(mapAt(lane))) return;
    stroke = { map: mapAt(lane), lane, from: levelAt(lane, e.clientX), id: e.pointerId, isTouch: e.pointerType !== 'mouse', isOnASign: !!e.target.closest('.steps'), startX: e.clientX, startY: e.clientY };
  });
  document.addEventListener('pointermove', e => {
    if (!stroke || e.pointerId !== stroke.id) return;
    if (!stroke.isSideways) {
      const across = Math.abs(e.clientX - stroke.startX), along = Math.abs(e.clientY - stroke.startY); if (stroke.isTouch && along >= SLOP && along >= across) { stroke = null; return; }
      if (across < SLOP || stroke.isTouch && along > across) return; stroke.isSideways = true; stroke.lane.setPointerCapture(e.pointerId);
    }
    if (!stroke.live && levelAt(stroke.lane, e.clientX) === stroke.from && !pastTheEnd(stroke.lane, e.clientX)) return;
    if (!stroke.live) begin({}, 'stroke'); paintTo(e.clientX);
  });
  document.addEventListener('pointerup', e => {
    if (e.pointerId !== stroke?.id) return; const { live, isSideways, isOnASign, map, lane, from } = stroke; if (live || !isSideways) { end(true); return; }
    stroke = null; isSpent = true; const folder = foldersIn(lane).find(({ level }) => level === from); if (folder && !isOnASign) press(map, folder);
  });
  document.addEventListener('pointercancel', e => { if (e.pointerId === stroke?.id) end(false); });
  addEventListener('blur', () => end(false));

  let pull = null; const RESTS = 260;
  document.addEventListener('pointerdown', e => {
    const spine = e.pointerType === 'mouse' && !e.button && e.target.closest?.(`${MAP} .strip .spine`), strip = spine && spine.closest('.strip');
    if (strip && strip.scrollWidth > strip.clientWidth + 1) pull = { spine, strip, id: e.pointerId, x: e.clientX, left: strip.scrollLeft };
  });
  document.addEventListener('pointermove', e => {
    if (e.pointerId !== pull?.id) return; const by = e.clientX - pull.x; if (!pull.live && Math.abs(by) < SLOP) return;
    if (!pull.live) { pull.live = true; pull.strip.dataset.pulled = ''; pull.spine.setPointerCapture(e.pointerId); } pull.strip.scrollLeft = pull.left - by;
  });
  for (const type of ['pointerup', 'pointercancel']) document.addEventListener(type, e => {
    if (e.pointerId !== pull?.id) return; const { strip, live } = pull, map = mapAt(strip); pull = null; if (!live) return;
    isSpent = true; look(map); goTo(map, of(map).view.first, true); setTimeout(() => delete strip.dataset.pulled, RESTS);
  });

  const isWhole = map => of(map).view?.isWhole ?? true, onPlayers = map => map.dataset.show === PLAYERS;
  const press = (map, { code, row, bar }, isSpan) => {
    const state = of(map), lane = bar.closest('.lane'), from = state.pressed, lit = chosen(map); state.pressed = state.at = code; state.anchor = null;
    if (isSpan && from && rowOf(from) === row) take(map, beside(map, row, between(lane, levelOf(from), levelOf(code)))); else if (isFresh(map)) take(map, [code]); else take(map, lit.has(code) ? [...lit].filter(each => each !== code) : [...lit, code]);
  };
  const pressLevel = (map, { level, players }) => {
    const lit = chosen(map), inUse = players ? [PLAYERS] : ['s', 'd'].filter(row => [...lit].some(code => rowOf(code) === row)), folders = foldersIn(map).filter(folder => folder.level === +(players ?? level));
    const those = [inUse, ['s'], ['d']].map(rows => folders.filter(({ row }) => rows.includes(row)).map(({ code }) => code)).find(codes => codes.length); if (!those) return;
    take(map, isFresh(map) ? those : those.every(code => lit.has(code)) ? [...lit].filter(code => !those.includes(code)) : [...lit, ...those]);
  };
  const USUAL = [20, 22];
  const pressName = (map, row) => {
    const lit = [...chosen(map)], rest = lit.filter(code => rowOf(code) !== row), own = foldersIn(map).filter(folder => folder.row === row);
    if (!isWhole(map) && (row === PLAYERS || onPlayers(map))) { turn(map, row === PLAYERS && !onPlayers(map)); return; }
    if (rest.length < lit.length) { take(map, rest); follow(map, { always: true }); return; }
    const levels = new Set(rest.filter(code => rowOf(code) !== PLAYERS).map(levelOf)), like = own.filter(({ level }) => levels.has(level)), usual = own.filter(({ level }) => level >= USUAL[0] && level <= USUAL[1]);
    take(map, beside(map, row, (row === PLAYERS ? own : [like, usual, own].find(some => some.length)).map(({ code }) => code))); follow(map);
  };
  document.addEventListener('click', e => {
    const map = mapAt(e.target); if (!map) return; if (isSpent && e.detail) { isSpent = false; e.preventDefault(); e.stopImmediatePropagation(); return; }
    const hit = what => e.target.closest(what), bar = hit('.bar'), sign = hit('[data-by]'), name = hit('.name'), cell = hit('.spine > span'), arrow = hit('.go');
    if (bar) press(map, folderAt(map, bar.parentElement.dataset.folder), e.shiftKey); else if (sign) tell(map, 'oddspicked', { folder: sign.closest('[data-folder]').dataset.folder, by: +sign.dataset.by }); else if (name) pressName(map, name.dataset.row); else if (cell && !isAsleep(map)) pressLevel(map, cell.dataset);
    else if (arrow) goBeside(map, of(map).view.first + +arrow.dataset.go, true);
  });

  const nextTo = (map, { code, row, level }, key) => {
    const folders = foldersIn(map), own = folders.filter(folder => folder.row === row), at = own.findIndex(folder => folder.code === code), rows = ROWS.filter(each => folders.some(folder => folder.row === each));
    if (key === 'Home') return own[0]; if (key === 'End') return own.at(-1); if (key === 'ArrowLeft') return own[at - 1]; if (key === 'ArrowRight') return own[at + 1];
    const to = rows[rows.indexOf(row) + (key === 'ArrowUp' ? -1 : 1)], far = folder => Math.abs(folder.level - level); return folders.filter(folder => folder.row === to).sort((a, b) => far(a) - far(b))[0];
  };
  const walk = (map, from, to, isSpan) => {
    const state = of(map), stretches = isSpan && to.row === from.row; if (stroke?.how === 'keys' && !stretches) end(true); state.anchor = stretches ? state.anchor ?? from.code : null; state.at = to.code; if (!isWhole(map)) turn(map, to.row === PLAYERS);
    show(map); to.bar.focus(); if (!stretches) return; if (!stroke?.live) begin({ map, lane: from.col.parentElement, from: levelOf(state.anchor) }, 'keys'); paint(between(stroke.lane, stroke.from, to.level));
  };
  const NEXT_DIGIT = 700; let typed = { code: '', text: '', at: 0 };
  const type = (map, { code }, digit, at) => {
    typed = { code, text: (typed.code === code && at - typed.at < NEXT_DIGIT ? typed.text : '') + digit, at }; const number = Math.min(MOST_CARDS, +typed.text); if (number) pick(map, of(map).to, { to: null, typed: number }, 'levelspicked');
  };
  document.addEventListener('keydown', e => {
    const bar = e.target.closest?.(`${MAP} .bar`), map = bar && mapAt(bar); if (!bar || e.ctrlKey || e.metaKey || e.altKey || isAsleep(map)) return;
    const folder = folderAt(map, bar.parentElement.dataset.folder), by = map.dataset.spread === 'odds' && { '+': 1, '-': -1 }[e.key];
    if (/^(Arrow(Left|Right|Up|Down)|Home|End)$/.test(e.key)) { const to = nextTo(map, folder, e.key); if (to) walk(map, folder, to, e.shiftKey); }
    else if (e.key === 'Enter' && is(map, 'enters')) { if (e.repeat) return; end(true); pick(map, of(map).to, { to: null, enters: true }, 'levelspicked'); }
    else if (/^\d$/.test(e.key) && is(map, 'types')) type(map, folder, e.key, e.timeStamp);
    else if (by) tell(map, 'oddspicked', { folder: folder.code, by }); else return;
    e.preventDefault();
  });
  addEventListener('keydown', e => { if (e.key !== 'Escape' || !stroke?.live) return; e.preventDefault(); e.stopImmediatePropagation(); of(stroke.map).anchor = null; end(false); }, true);
  document.addEventListener('keyup', e => { if (e.key === 'Shift' && stroke?.how === 'keys') end(true); });
  document.addEventListener('focusout', e => { if (stroke?.how === 'keys' && !e.relatedTarget?.closest?.(`${MAP} .bar`)) end(true); });

  const SOON = 240, EDGE = 6; let soon = 0;
  const hush = map => { clearTimeout(soon); const box = $('.peek', map); if (box && !box.hidden) box.hidden = true; };
  const peek = (map, folder) => {
    const box = $('.peek', map), { bar, col, row } = folder, [left, whole] = [+bar.dataset.left, +bar.dataset.all], { one, many, out } = box.dataset; if (stroke?.live || pull?.live) return;
    draws(box, 0, folder); write($('b', box.lastElementChild), put(left === 1 ? one : many, figure(map, left))); const [away, another] = [$('.out', box), $('.another', box)]; away.hidden = !out || left === whole; if (!away.hidden) write(away, put(out, figure(map, whole - left), figure(map, whole)));
    another.hidden = col.dataset.other === undefined || bar.getAttribute('aria-pressed') === 'true'; box.hidden = false;
    const home = boxOf(map), at = boxOf($('.box', bar)), number = boxOf($('.n', bar)), { offsetWidth: wide, offsetHeight: high } = box, middle = at.left + at.width / 2 - home.left, over = number.top - home.top - high - 4, isBelow = row === 'd', isBesideIt = !isBelow && over < 0, right = middle + at.width / 2 + EDGE;
    const x = !isBesideIt ? middle - wide / 2 : right + wide <= home.width ? right : middle - at.width / 2 - EDGE - wide; box.style.left = `${Math.max(0, Math.min(x, home.width - wide))}px`; box.style.top = `${isBesideIt ? 0 : isBelow ? number.bottom - home.top + 4 : over}px`;
  };
  document.addEventListener('pointerover', e => {
    const map = mapAt(e.target); if (!map) return; hush(map); const col = e.pointerType === 'mouse' && e.target.closest('[data-folder]'); if (col) soon = setTimeout(() => { if (col.isConnected) peek(map, folderAt(map, col.dataset.folder)); }, SOON);
  });
  document.addEventListener('pointerout', e => { const map = mapAt(e.target); if (map && !map.contains(e.relatedTarget)) hush(map); });
  document.addEventListener('focusin', e => { if (e.target.matches?.(`${MAP} .bar:focus-visible`)) peek(mapAt(e.target), folderAt(mapAt(e.target), e.target.parentElement.dataset.folder)); });
  document.addEventListener('focusout', e => { const map = mapAt(e.target); if (map) hush(map); });

  watch(MAP, (map, to, isMoved) => { of(map).to = to; show(map); if (isMoved && !strokeOn(map)) follow(map); }, ['data-suggested', 'data-left', 'data-levels', 'data-many']);
})();
