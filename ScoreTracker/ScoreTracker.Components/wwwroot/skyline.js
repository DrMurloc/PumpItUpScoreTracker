(() => {
  const SKY = '.piu-skyline', TOWER = `${SKY} button.tower`, COLUMNS = 12, GLOWS_FOR = 14, BLEED = 6, SPARK = 5;
  const PAST = [[10, 2], [36, 3], [110, 4], [Infinity, 6]], NIGHT = [[8, 1], [18, 2], [40, 3], [80, 4], [Infinity, 6]], PARTS = [1, 2, 3, 4, 6, 12], SMALL = .043, LARGE = .088, BESIDE_A_PAST = .66, DARK = .076;
  const skies = new WeakMap(), written = new WeakMap(), shown = new WeakMap(), all = (what, part) => [...part.querySelectorAll(what)], most = numbers => Math.max(0, ...numbers);
  const inA = (many, row) => Math.ceil(many / row), aRow = (many, ladder) => ladder.find(([to]) => many <= to)[1], fewest = (many, rows, from) => PARTS.find(row => row >= from && inA(many, row) <= rows) ?? COLUMNS;

  const upTo = ({ sums }, at) => at < 0 ? 0 : sums[Math.min(at, sums.length - 1)] ?? 0, added = (tower, at) => upTo(tower, at) - upTo(tower, at - 1);
  const plan = (towers, at, here) => {
    const own = towers.filter(({ isShared }) => !isShared), base = own.length ? own : towers, last = Math.max(at, here), small = aRow(most(base.map(({ of }) => of.length)), PAST), night = most(base.map(tower => added(tower, at))), large = aRow(night, NIGHT);
    const peak = Math.max(1, ...base.map(tower => inA(upTo(tower, last), small))), high = Math.max(1, inA(night, large));
    const shapes = towers.map(tower => {
      const every = upTo(tower, last), fresh = added(tower, at), old = upTo(tower, at - 1), out = every - old - fresh, isTight = tower.isShared && own.length > 0, row = isTight ? fewest(every, peak, small) : small, wide = isTight ? fewest(fresh, high, large) : large;
      const by = isTight ? Math.min(1, peak / Math.max(1, inA(every, row))) : 1, largeBy = isTight ? Math.min(1, high / Math.max(1, inA(fresh, wide))) : 1, under = inA(old, row) * by;
      return { old, fresh, out, row, wide, by, largeBy, under, lit: inA(fresh, wide) * largeBy, over: fresh ? inA(out, row) * by : inA(old + out, row) * by - under };
    });
    const hasAPast = shapes.some(({ under, over }) => under + over), l = Math.min(LARGE, (hasAPast ? BESIDE_A_PAST : 1) / Math.max(1, ...shapes.map(({ lit }) => lit)));
    const s = Math.min(SMALL, l / 1.7, ...shapes.filter(({ under, over }) => under + over).map(({ under, lit, over }) => (1 - lit * l) / (under + over)));
    return { s, l, shapes, tall: shapes.map(({ under, lit, over }) => (under + over) * s + lit * l) };
  };
  const inTheDark = towers => { const shapes = towers.map(({ of }) => ({ old: of.length, fresh: 0, out: 0, row: 3, by: 1 })); return { s: DARK, l: 0, shapes, tall: shapes.map(({ old, row }) => inA(old, row) * DARK) }; };

  const partsOf = plot => {
    if (!plot.firstElementChild) plot.append(...['glow', 'house', 'picture', 'own', 'up'].map(className => Object.assign(document.createElement(className === 'picture' ? 'canvas' : 'span'), { className })));
    const [glow, house, picture, own, up] = plot.children; return { glow, house, picture, own, up };
  };
  const read = sky => {
    const state = skies.get(sky) ?? skies.set(sky, {}).get(sky), isDark = sky.dataset.load !== undefined, given = +(sky.dataset.at ?? 0), listIn = (el, what) => JSON.parse(el.dataset[what] ?? '[]');
    const towers = all('.street', sky).flatMap((street, side) => all('.tower', street).map(el => {
      const of = listIn(el, 'lights').flatMap(([session, many]) => Array(many).fill(session)), sums = Array((of.at(-1) ?? -1) + 1).fill(0), better = new Map(), plot = el.querySelector('.plot');
      for (const session of of) sums[session]++; for (let at = 1; at < sums.length; at++) sums[at] += sums[at - 1]; for (const [session, light] of listIn(el, 'better')) better.set(session, [...better.get(session) ?? [], light]);
      const parts = partsOf(plot), most = Math.max(0, ...sums.map((sum, at) => sum - (sums[at - 1] ?? 0))); if (parts.own.childElementCount < most) parts.own.append(...Array.from({ length: most - parts.own.childElementCount }, () => document.createElement('i')));
      return { el, side, plot, of, sums, better, turns: listIn(el, 'turns'), isShared: el.dataset.shared !== undefined, ...parts };
    }));
    const last = most(towers.map(({ sums }) => sums.length - 1)), plans = isDark ? [inTheDark(towers)] : Array.from({ length: last + 1 }, (_, at) => [plan(towers, at, at), plan(towers, at, last)]).flat(), talls = [0, 1].map(side => most(plans.flatMap(({ tall }) => tall.filter((_, i) => towers[i].side === side))));
    Object.assign(state, { towers, talls, isDark, says: listIn(sky, 'says'), figures: new Intl.NumberFormat(sky.closest('[lang]')?.lang || 'en') }); if (state.given !== given) Object.assign(state, { given, at: given, here: given });
    if (isDark) return; const stop = towers.find(({ el }) => el === document.activeElement) ?? towers.find(({ el }) => el.tabIndex === 0) ?? towers[0]; for (const { el } of towers) el.tabIndex = el === stop.el ? 0 : -1;
  };

  const write = (el, name, value) => { const was = written.get(el) ?? written.set(el, {}).get(el); if (was[name] === value) return; was[name] = value; el.style.setProperty(name, value); }, inPixels = size => `${size.toFixed(2)}px`;
  const measure = sky => {
    const state = skies.get(sky), { towers, talls } = state;
    for (const { plot, side } of towers) write(plot, '--tall', talls[side].toFixed(4));
    state.rooms = talls.map((tall, side) => { const plot = towers.find(tower => tower.side === side)?.plot; if (!plot || !tall) return { wide: 0, high: 0 }; const its = getComputedStyle(plot); return { wide: plot.getBoundingClientRect().width, high: parseFloat(its.height) / tall, tall: parseFloat(its.height), air: parseFloat(its.getPropertyValue('--air')) }; });
    state.ink = getComputedStyle(sky).getPropertyValue('--mix-ink').trim(); state.dots = Math.min(3, devicePixelRatio || 1);
    for (const tower of towers) { const { wide, tall } = state.rooms[tower.side]; tower.color = getComputedStyle(tower.el).getPropertyValue('--c').trim(); if (!wide) continue; const { picture } = tower; picture.width = Math.round((wide + 2 * BLEED) * state.dots); picture.height = Math.round((tall + 2 * BLEED) * state.dots); tower.x = picture.getContext('2d'); tower.x.setTransform(state.dots, 0, 0, state.dots, 0, 0); }
  };

  const paint = ({ x, color, of, better }, { old, fresh, out, row, by }, { wide, high, tall, air }, s, litHigh, { at, ink, dots, isDark }) => {
    const pitch = high * s * by, gap = Math.min(air, high * s * .3) * by, aside = Math.min(air / 2, .5), each = wide / row, ground = BLEED + tall, soft = Math.min(1, high * s * .25), snap = size => Math.round(size * dots) / dots;
    const light = (alpha, places, over = 0) => {
      x.globalAlpha = alpha; x.beginPath();
      for (const place of places) { const left = snap(BLEED + place % row * each + aside), low = ground - over - Math.floor(place / row) * pitch, foot = snap(low), top = Math.min(foot - 1 / dots, snap(low - pitch + gap)); x.roundRect(left, top, Math.max(1 / dots, snap(BLEED + (place % row + 1) * each - aside) - left), foot - top, soft); }
      x.fill();
    };
    const run = (from, to) => Array.from({ length: to - from }, (_, i) => from + i), ageOf = place => Math.min(GLOWS_FOR, at - of[place]);
    x.clearRect(0, 0, wide + 2 * BLEED, ground + BLEED); x.fillStyle = color;
    for (let from = 0, to = 0; from < old; from = to) { while (to < old && ageOf(to) === ageOf(from)) to++; light(isDark ? .17 : .48 - .24 * ageOf(from) / GLOWS_FOR, run(from, to)); }
    if (out) light(.09, fresh ? run(0, out) : run(old, old + out), fresh ? inA(old, row) * pitch + litHigh : 0);
    const shining = better.get(at)?.filter(place => place < old); if (!shining?.length) return;
    x.shadowColor = color; x.shadowBlur = SPARK * dots; light(1, shining); x.shadowColor = 'transparent'; x.fillStyle = ink; light(.58, shining);
  };

  const LANDS = [{ opacity: 0, translate: '0 1.75rem' }, { opacity: 1, translate: '0 0', filter: 'brightness(1)', offset: .55 }, { filter: 'brightness(1.35)', offset: .7 }, { opacity: 1, translate: '0 0', filter: 'none' }], RISES = [{ opacity: 0 }, { opacity: 1 }];
  const land = lights => {
    const step = Math.min(60, 1500 / lights.length), late = { duration: 700, delay: 500, easing: 'ease-out', fill: 'backwards' };
    return lights.sort((a, b) => a.turn - b.turn).flatMap(({ light, tower, isFirst }, i) => [light.animate(LANDS, { duration: 420, delay: i * step, easing: 'cubic-bezier(.2,.8,.2,1)', fill: 'backwards' }), ...isFirst ? [tower.up.animate(RISES, late), tower.glow.animate(RISES, late)] : []]);
  };

  const draw = (sky, isOpened = false) => {
    const state = skies.get(sky), { towers, talls, rooms, at, here, isDark, says, figures } = state; if (!rooms.some(({ wide }) => wide)) return;
    const { s, l, shapes, tall } = isDark ? inTheDark(towers) : plan(towers, at, here), fits = Math.min(1, ...tall.map((its, i) => its ? talls[towers[i].side] / its : 1)), isOther = state.drawn !== at, coming = [];
    if (isOther) { state.landing?.forEach(each => each.cancel()); state.landing = []; } state.drawn = at;
    towers.forEach((tower, i) => {
      const { el, glow, house, own, up, turns } = tower, shape = shapes[i], { old, fresh } = shape, room = rooms[tower.side]; if (!room.wide) return;
      const pitch = room.high * l * fits * shape.largeBy, gap = Math.min(room.air + .5, room.high * l * fits * .22) * shape.largeBy, litHigh = shape.lit * room.high * l * fits; paint(tower, shape, room, s * fits, litHigh, state); if (isDark) return;
      const under = shape.under * room.high * s * fits, was = isOther && isOpened ? 0 : shown.get(own) ?? 0; shown.set(own, fresh); write(house, 'height', inPixels(tall[i] * room.high * fits)); for (const each of [glow, own, up]) write(each, 'display', fresh ? 'block' : 'none');
      if (fresh) {
        for (const [part, name, value] of [[glow, 'bottom', under], [glow, 'height', litHigh], [own, 'bottom', under], [own, '--light', pitch - gap], [own, '--between', gap], [up, 'bottom', under + litHigh]]) write(part, name, inPixels(value)); write(own, '--span', `${100 / shape.wide}%`); up.dataset.more = `+${figures.format(fresh)}`;
        [...own.children].forEach((light, j) => { write(light, 'display', j < fresh ? 'block' : 'none'); if (j >= was && j < fresh) coming.push({ light, tower, turn: turns[old + j] ?? 0, isFirst: j === 0 }); });
      }
      PIU.lights.write(el.lastElementChild, says[fresh ? 1 : 0].replace('{0}', () => el.dataset.name).replace('{1}', figures.format(old + fresh)).replace('{2}', figures.format(fresh)));
    });
    if (isOpened && coming.length && sky.dataset.live !== undefined && !PIU.calm()) state.landing.push(...land(coming));
  };

  const go = (sky, at, isHeld) => { const state = skies.get(sky), opens = !isHeld && state?.here !== at; if (!state || state.at === at && !opens) return; state.at = at; if (opens) Object.assign(state, { here: at, drawn: null }); draw(sky, opens); };

  const afresh = sky => { measure(sky); draw(sky); }, isTheServers = ({ type, target }) => type === 'attributes' || !target.closest('.plot'); let sizes = null, mixes = null;
  PIU.arrives(SKY, sky => {
    const open = () => { read(sky); measure(sky); draw(sky, true); }; open();
    new MutationObserver(seen => { if (seen.some(isTheServers)) open(); }).observe(sky, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-at', 'data-lights', 'data-better', 'data-turns', 'data-load', 'data-name', 'data-says'] });
    sizes ??= new ResizeObserver(seen => requestAnimationFrame(() => new Set(seen.map(({ target }) => target.closest(SKY))).forEach(part => { if (part?.isConnected) afresh(part); }))); sizes.observe(sky.firstElementChild);
    if (!mixes) { mixes = new MutationObserver(() => all(SKY, document).forEach(afresh)); mixes.observe(document, { subtree: true, attributes: true, attributeFilter: ['data-mix'] }); }
  });
  document.addEventListener('focusin', e => { const on = e.target.closest?.(TOWER); if (on) for (const tower of all('button.tower', on.closest(SKY))) tower.tabIndex = tower === on ? 0 : -1; });
  document.addEventListener('keydown', e => {
    const on = e.target.closest?.(TOWER), way = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1, Home: -Infinity, End: Infinity }[e.key]; if (!on || !way || e.altKey || e.ctrlKey || e.metaKey) return;
    const towers = all('button.tower', on.closest(SKY)); e.preventDefault(); towers[Math.max(0, Math.min(towers.length - 1, towers.indexOf(on) + way))].focus();
  });
  PIU.skyline = { go };
})();
