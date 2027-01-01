(() => {
  const all = (what, within = document) => [...within.querySelectorAll(what)];

  const MAP = '.piu-partmap', TIES = '.ties', PHONE = 0, WIDE = 2, drawn = new WeakMap(), watched = new WeakSet();
  const curve = (x1, y1, x2, y2) => { const half = (x1 + x2) / 2; return `C${half} ${y1} ${half} ${y2} ${x2} ${y2}`; };
  const bend = corners => corners.map(([x, y], i) => {
    const before = corners[i - 1], after = corners[i + 1]; if (!before) return `M${x} ${y}`; if (!after) return `L${x} ${y}`;
    const round = (from, to) => Math.min(10, Math.abs(to - from) / 2) * Math.sign(to - from); return `L${x - round(before[0], x)} ${y - round(before[1], y)}Q${x} ${y} ${x + round(x, after[0])} ${y + round(y, after[1])}`;
  }).join('');

  const linesOf = (map, ties, box, way) => {
    const nodes = new Map(all('[data-node]', map).map(el => [el.dataset.node, { ...box(el), side: el.dataset.side, column: +el.dataset.column, row: +el.dataset.row }])), parts = [...nodes.values()].filter(each => !each.side), last = Math.max(...parts.map(each => each.column));
    const rows = Math.max(...parts.map(each => each.row)), edges = (row, edge) => parts.filter(each => each.row === row).map(each => each[edge]), under = row => { const low = Math.max(...edges(row, 'bottom')); return row < rows ? (low + Math.min(...edges(row + 1, 'top'))) / 2 : low + 7; };
    return ties.flatMap(([from, to, condition]) => {
      const a = nodes.get(from), b = nodes.get(to); if (!a || !b || (way < WIDE && !condition)) return []; const line = { id: `${from}>${to}`, condition };
      if (a.side === 'ground') { const isOnIt = b.row === rows, x = isOnIt ? b.center : b.left - 13; return [{ ...line, ends: [[x, a.top]], d: isOnIt ? `M${x} ${a.top}V${b.bottom}` : bend([[x, a.top], [x, b.middle], [b.left, b.middle]]) }]; }
      if (way < WIDE && a.side) {
        const isAbove = a.middle < b.middle, y = isAbove ? a.bottom + 5 : a.top - 5, isRight = b.column === last, start = [a.center, isAbove ? a.bottom : a.top], x = isRight ? b.right + 8 : b.left - 8;
        if (isAbove && b.row === 1) return [{ ...line, ends: [], d: a.center > b.left + 10 && a.center < b.right - 10 ? `M${a.center} ${a.bottom}V${b.top}` : bend([start, [a.center, y], [b.center, y], [b.center, b.top]]) }];
        return [{ ...line, ends: [], d: bend([start, [a.center, y], [x, y], [x, b.middle], [isRight ? b.right : b.left, b.middle]]) }];
      }
      const [x1, x2] = a.side === 'right' ? [a.left, b.right] : [a.right, b.left], ends = way < WIDE ? [] : [[x1, a.middle], [x2, b.middle]];
      if (a.side || b.column - a.column === 1) return [{ ...line, ends, d: `M${x1} ${a.middle}${curve(x1, a.middle, x2, b.middle)}` }];
      const next = parts.find(each => each.column === a.column + 1), gap = next.left - a.right, lane = under(Math.max(1, Math.min(a.row, b.row, rows - 1)));
      return [{ ...line, ends, d: `M${x1} ${a.middle}${curve(x1, a.middle, x1 + gap, lane)}L${x2 - gap} ${lane}${curve(x2 - gap, lane, x2, b.middle)}` }];
    });
  };
  const make = name => document.createElementNS('http://www.w3.org/2000/svg', name);
  const paint = (svg, lines) => {
    const isFirst = !drawn.get(svg)?.size, had = drawn.get(svg) ?? new Map(), now = new Map(), [quiet, lit, knots] = svg.childElementCount ? svg.children : [make('g'), make('g'), make('g')]; if (!svg.childElementCount) svg.append(quiet, lit, knots);
    for (const { id, condition, d } of lines) {
      const key = `${id} ${condition}`, path = had.get(key) ?? make('path'); path.setAttribute('d', d); now.set(key, path); if (had.has(key)) continue;
      if (condition) path.dataset.condition = condition; (condition ? lit : quiet).append(path);
      if (!isFirst && condition && condition !== 'goes-on') { path.setAttribute('pathLength', 1); path.dataset.draws = ''; path.addEventListener('animationend', () => { delete path.dataset.draws; }); }
    }
    had.forEach((path, key) => { if (!now.has(key)) path.remove(); }); drawn.set(svg, now);
    const ends = new Map(); for (const { condition, ends: both } of lines) for (const [x, y] of both) { const at = `${Math.round(x)} ${Math.round(y)}`; if (!ends.get(at)?.condition) ends.set(at, { x, y, condition }); }
    knots.replaceChildren(...[...ends.values()].sort((a, b) => !!a.condition - !!b.condition).map(({ x, y, condition }) => { const knot = make('circle'); knot.setAttribute('cx', x); knot.setAttribute('cy', y); knot.setAttribute('r', 3.5); if (condition) knot.dataset.condition = condition; return knot; }));
  };
  const lay = map => {
    const inside = map.querySelector('.in'), svg = map.querySelector(TIES), at = inside.getBoundingClientRect(), way = +getComputedStyle(inside).getPropertyValue('--way'); if (!at.width) return;
    const scale = Math.abs(at.width - inside.offsetWidth) < 1 ? 1 : at.width / inside.offsetWidth, across = x => (x - at.left) / scale, down = y => (y - at.top) / scale;
    const box = el => { const { left, right, top, bottom } = el.getBoundingClientRect(); return { left: across(left), right: across(right), top: down(top), bottom: down(bottom), center: across((left + right) / 2), middle: down((top + bottom) / 2) }; };
    paint(svg, way === PHONE ? [] : linesOf(map, JSON.parse(svg.dataset.ties), box, way));
  };
  const mapOf = el => el.closest?.(MAP), sizes = new ResizeObserver(seen => new Set(seen.map(({ target }) => mapOf(target))).forEach(map => { if (map) lay(map); }));
  const watch = map => { for (const each of [map, ...all('[data-node]', map)]) if (!watched.has(each)) { watched.add(each); sizes.observe(each); } };
  const turns = new MutationObserver(seen => new Set(seen.filter(({ target, type }) => type === 'attributes' || !target.closest(TIES)).map(({ target }) => mapOf(target))).forEach(map => { if (map) { watch(map); lay(map); } }));
  PIU.arrives(MAP, map => { watch(map); lay(map); turns.observe(map, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-ties'] }); });

  const CLOCK = '.clock[data-since]', SECOND = 1000, MINUTE = 60, HOUR = 3600, two = n => String(n).padStart(2, '0'); let timer = 0;
  const since = clock => Math.max(0, Date.now() - clock.dataset.since), written = s => s < HOUR ? `${Math.floor(s / MINUTE)}:${two(s % MINUTE)}` : `${Math.floor(s / HOUR)}:${two(Math.floor(s % HOUR / MINUTE))}:${two(s % MINUTE)}`;
  const turn = () => {
    const clocks = all(CLOCK); clearTimeout(timer); timer = 0; if (!clocks.length) return;
    for (const clock of clocks) { const words = written(Math.floor(since(clock) / SECOND)); if (clock.textContent !== words) clock.textContent = words; }
    timer = setTimeout(turn, Math.min(...clocks.map(clock => SECOND - since(clock) % SECOND)));
  };
  PIU.arrives(CLOCK, turn);

  const HOURS = '.piu-hourtracks', AN_HOUR = 36e5, picked = new WeakMap(), sayingsOf = tracks => JSON.parse(tracks.dataset.says);
  const read = (tracks, at) => {
    const input = tracks.querySelector('input'), line = tracks.querySelector('.read'), hours = sayingsOf(tracks), isThere = at >= 0 && at < hours.length; if (isThere) picked.set(tracks, +tracks.dataset.from + at * AN_HOUR); else picked.delete(tracks);
    tracks.toggleAttribute('data-read', isThere); all('[data-on]', tracks).forEach(bar => { if (!isThere || [...bar.parentElement.children].indexOf(bar) !== at) bar.removeAttribute('data-on'); }); line.querySelector('.said')?.remove();
    if (!isThere) { input.value = input.max; input.setAttribute('aria-valuetext', line.firstElementChild.textContent); return; }
    all('[data-kind=bars] .plot', tracks).forEach(plot => plot.children[at]?.setAttribute('data-on', '')); tracks.style.setProperty('--at', (at + .5) / hours.length); input.value = at; input.setAttribute('aria-valuetext', hours[at].join(', '));
    const said = Object.assign(document.createElement('span'), { className: 'said' }), [name, ...held] = hours[at]; said.append(Object.assign(document.createElement('b'), { textContent: name }), ...held.flatMap(words => [' ', Object.assign(document.createElement('span'), { className: 'held', textContent: words })])); line.append(said);
  };
  const again = tracks => { if (picked.has(tracks)) read(tracks, Math.round((picked.get(tracks) - tracks.dataset.from) / AN_HOUR)); };
  const news = new MutationObserver(seen => new Set(seen.map(({ target }) => target)).forEach(again));
  PIU.arrives(HOURS, tracks => news.observe(tracks, { attributes: true, attributeFilter: ['data-from', 'data-says'] }));
  document.addEventListener('click', e => {
    const plot = e.target.closest?.(`${HOURS} .track:not([data-kind=axis]) .plot`); if (!plot) return; const tracks = plot.closest(HOURS), { left, width } = plot.getBoundingClientRect(), many = sayingsOf(tracks).length;
    read(tracks, Math.max(0, Math.min(many - 1, Math.floor((e.clientX - left) / width * many)))); tracks.querySelector('input').focus({ preventScroll: true });
  });
  document.addEventListener('input', e => { if (e.target.matches?.(`${HOURS} input`)) read(e.target.closest(HOURS), +e.target.value); });
  document.addEventListener('keydown', e => { const input = e.target; if (['ArrowRight', 'End'].includes(e.key) && input.matches?.(`${HOURS} input`) && !input.closest(HOURS).hasAttribute('data-read')) read(input.closest(HOURS), +input.max); });
})();
