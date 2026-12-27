(() => {
  const BOARD = '.piu-lineboard', MAP = '.piu-linemap', PICTURE = `:is(${BOARD}, ${MAP})`, LINES = '.piu-lines', A_LINE = `${LINES} > [data-id]`, END = '.piu-lineend', ROW = '.piu-listrow';
  const PARTS = ':scope > .in, .hub, .hub > *, .ends, .ends > *, .rack, .stop, .strand, .shows', all = (what, within = document) => [...within.querySelectorAll(what)];
  const pictures = new Set(), drawn = new WeakMap(), pressed = new WeakSet(), watched = new WeakSet(), moves = new WeakMap(); let lit = null;
  const living = what => { for (const each of pictures) if (!each.isConnected) pictures.delete(each); return [...pictures].filter(each => each.matches(what)); };
  const rowOf = end => end.closest(ROW), endNamed = (board, id) => all(END, board).find(end => end.dataset.end === id);

  const over = (a, b) => { const swing = Math.max(36, (b.x - a.x) * .55); return `M${a.x} ${a.y}C${a.x + swing} ${a.y} ${b.x - swing} ${b.y} ${b.x} ${b.y}`; };
  const besides = (a, b, lane, round) => { const r = Math.min(round, Math.abs(b.y - a.y) / 2), way = b.y < a.y ? -1 : 1; return `M${a.x} ${a.y}H${lane + r}Q${lane} ${a.y} ${lane} ${a.y + way * r}V${b.y - way * r}Q${lane} ${b.y} ${lane + r} ${b.y}H${b.x}`; };
  const ARROWS = { right: [-7, -5, -7, 5], left: [7, -5, 7, 5], down: [-5, -7, 5, -7], up: [-5, 7, 5, 7] }, arrow = (x, y, way) => { const [a, b, c, d] = ARROWS[way]; return `M${x + a} ${y + b}L${x} ${y}L${x + c} ${y + d}`; };
  const cross = (x, y) => `M${x - 5} ${y - 5}l10 10M${x + 5} ${y - 5}l-10 10`, ring = (x, y) => `M${x - 4.5} ${y}a4.5 4.5 0 1 0 9 0a4.5 4.5 0 1 0 -9 0`;

  const kindOf = end => { const box = end.querySelector('.tap input'); return box && !box.checked ? 'off' : end.dataset.wire ?? (rowOf(end)?.dataset.asked === undefined ? null : 'could-be'); };
  const isShown = el => el.getClientRects().length > 0, seatOf = ({ left, middle }) => ({ x: left, y: middle }), edgeOf = ({ left, top, middle }) => ({ x: left + 1, y: Math.min(top + 27, middle) });
  const toTheRows = (board, box, isDown) => {
    const starts = all('[data-start]', board);
    return all(END, board).flatMap(end => {
      const at = starts.findIndex(start => start.dataset.start === end.dataset.from), kind = kindOf(end), row = rowOf(end) ?? end; if (at < 0 || !kind || !isShown(row)) return [];
      const from = box(starts[at]), { x, y } = isShown(end) ? seatOf(box(end.firstElementChild)) : edgeOf(box(row)), isCut = kind === 'broken', id = end.dataset.end;
      const d = isDown ? besides({ x: from.left, y: from.middle }, { x: isCut ? x - 11 : x, y }, 5 * (at - starts.length) + .5, isCut ? 5 : 9) : over({ x: from.right, y: from.middle }, { x: isCut ? x - 23 : x, y });
      return [{ id, kind, d, mark: isCut ? cross(x - (isDown ? 5 : 12), y) : '', isSeveral: end.dataset.several !== undefined, canBePressed: !isDown && row.dataset.press !== undefined, isLit: lit?.board === board && lit.id === id }];
    });
  };
  const betweenTheStops = (map, box, isDown) => {
    const stops = all('.stop', map).map(box), rem = parseFloat(getComputedStyle(document.documentElement).fontSize) / 16;
    return ['in', 'out'].flatMap((side, k) => {
      const from = stops[k], to = stops[k + 1], strands = all(`[data-side=${side}] .strand`, map);
      return strands.map((strand, i) => {
        const { strand: id, wire: kind, tone } = strand.dataset, isBack = strand.dataset.back !== undefined, isCut = kind === 'broken', hasArrow = !isCut && kind !== 'could-be', line = { id, kind, tone, isLit: strand.hasAttribute('aria-current') };
        if (isDown) {
          const x = (15 + 13 * i) * rem, words = box(strand), y = (words.top + Math.min(words.bottom, words.top + 58 * rem)) / 2, [a, b] = [from.bottom, to.top];
          return { ...line, d: isCut ? `M${x} ${a}V${y - 11}M${x} ${y + 11}V${b}` : `M${x} ${a}V${b}`, arrow: hasArrow ? isBack ? arrow(x, a + 2, 'up') : arrow(x, b - 2, 'down') : '', mark: isCut ? cross(x, y) : ring(x, y) };
        }
        const rail = box(strand.querySelector('.rail')), y = rail.bottom, off = (i - (strands.length - 1) / 2) * 9, a = { x: from.right, y: from.middle + off }, b = { x: to.left, y: to.middle + off };
        const first = (rail.left - a.x) * .6, last = (b.x - rail.right) * .6, at = isBack ? rail.left + 12 : rail.right - 12;
        const d = `M${a.x} ${a.y}C${a.x + first} ${a.y} ${rail.left - first} ${y} ${rail.left} ${y}H${isCut ? `${at - 11}M${at + 11} ${y}H` : ''}${rail.right}C${rail.right + last} ${y} ${b.x - last} ${b.y} ${b.x} ${b.y}`;
        return { ...line, d, arrow: hasArrow ? isBack ? arrow(rail.left + 1, y, 'left') : arrow(rail.right - 1, y, 'right') : '', mark: isCut ? cross(at, y) : '' };
      });
    });
  };

  const make = (name, look) => { const el = document.createElementNS('http://www.w3.org/2000/svg', name); if (look) el.setAttribute('class', look); return el; };
  const put = (g, look, d = '') => { const path = g.querySelector(`.${look}`); if (path && path.getAttribute('d') !== d) path.setAttribute('d', d); };
  const RUNS = ['picked', 'shared', 'careful', 'broken'], runs = kind => RUNS.includes(kind);
  const move = async (g, how) => {
    const mine = {}, paths = how === 'comes' ? [] : all('.line, .inner', g); moves.set(g, mine); g.dataset.moves = how; for (const path of paths) path.setAttribute('pathLength', 1);
    await Promise.allSettled(g.getAnimations({ subtree: true }).map(each => each.finished)); if (moves.get(g) !== mine) return;
    delete g.dataset.moves; for (const path of paths) path.removeAttribute('pathLength');
  };
  const goBack = (svg, g) => { delete g.dataset.id; svg.append(g); void move(g, 'back').then(() => g.remove()); };
  const paint = (svg, lines) => {
    const had = drawn.get(svg) ?? new Map(), mayMove = pressed.has(svg) && !PIU.calm(), now = new Map();
    for (const { id, kind, tone, d, arrow, mark, isSeveral, canBePressed, isLit } of lines) {
      const g = had.get(id) ?? make('g'), was = g.dataset.wire, isNew = was !== kind; now.set(id, g);
      if (isNew) {
        if (mayMove && kind === 'off' && runs(was)) goBack(svg, g.cloneNode(true));
        Object.assign(g.dataset, { id, wire: kind }); g.replaceChildren(...['reach', 'line', ...kind === 'careful' ? ['inner'] : [], 'arrow', 'mark'].map(look => make('path', look)));
        if (kind === 'off') svg.prepend(g); else svg.append(g);
      }
      if (tone) g.dataset.tone = tone; else delete g.dataset.tone;
      g.toggleAttribute('data-several', !!isSeveral); g.toggleAttribute('data-lit', isLit); put(g, 'line', d); put(g, 'inner', d); put(g, 'reach', canBePressed ? d : ''); put(g, 'arrow', arrow); put(g, 'mark', mark);
      if (isNew && mayMove && kind !== 'off') void move(g, runs(kind) ? 'draws' : 'comes');
    }
    had.forEach((g, id) => { if (now.has(id)) return; if (mayMove && runs(g.dataset.wire)) goBack(svg, g); else g.remove(); });
    drawn.set(svg, now);
  };
  const lay = picture => {
    const svg = picture.querySelector(LINES), at = svg?.getBoundingClientRect(); if (!at?.width) return;
    const wide = picture.getBoundingClientRect().width, scale = Math.abs(wide - picture.offsetWidth) < 1 ? 1 : wide / picture.offsetWidth, across = x => (x - at.left) / scale, down = y => (y - at.top) / scale;
    const box = el => { const { left, right, top, bottom } = el.getBoundingClientRect(); return { left: across(left), right: across(right), top: down(top), bottom: down(bottom), middle: down((top + bottom) / 2) }; };
    const isMap = picture.matches(MAP), way = +getComputedStyle(svg).getPropertyValue('--way'); paint(svg, isMap ? betweenTheStops(picture, box, way < 2) : toTheRows(picture, box, way < 1));
  };
  const layAll = () => living(PICTURE).forEach(lay);

  const pictureOf = el => el.closest?.(PICTURE), sizes = new ResizeObserver(seen => new Set(seen.map(({ target }) => pictureOf(target))).forEach(picture => { if (picture) lay(picture); }));
  const watch = picture => { for (const part of [picture, ...all(`${PARTS}, ${ROW}`, picture)]) if (!watched.has(part)) { watched.add(part); sizes.observe(part); } };
  const turns = new MutationObserver(seen => new Set(seen.filter(({ target }) => !target.closest(LINES)).map(({ target }) => pictureOf(target))).forEach(picture => { if (picture) { watch(picture); lay(picture); } }));
  PIU.arrives(PICTURE, picture => {
    pictures.add(picture); watch(picture); lay(picture);
    turns.observe(picture, { subtree: true, childList: true, attributes: true, attributeFilter: ['aria-current', 'data-asked', 'data-back', 'data-from', 'data-on', 'data-several', 'data-start', 'data-tone', 'data-wire'] });
  });
  document.fonts.addEventListener('loadingdone', layAll);
  for (const type of ['change', 'settled']) document.addEventListener(type, e => { const board = e.target.closest?.(BOARD); if (board) lay(board); });
  document.addEventListener('scroll', () => living(BOARD).forEach(lay), { capture: true, passive: true });
  document.addEventListener('click', () => living(PICTURE).forEach(picture => pressed.add(picture.querySelector(LINES))), true);

  const light = el => {
    const board = el?.closest?.(BOARD), id = board && (el.closest(A_LINE)?.dataset.id ?? el.closest(ROW)?.querySelector(END)?.dataset.end), next = id ? { board, id } : null; if (lit?.board === next?.board && lit?.id === next?.id) return;
    lit = next; living(BOARD).forEach(each => all(A_LINE, each).forEach(g => g.toggleAttribute('data-lit', each === board && g.dataset.id === id)));
  };
  for (const type of ['pointerover', 'focusin']) document.addEventListener(type, e => { if (pictures.size > 0) light(e.target); });
  for (const type of ['pointerout', 'focusout']) document.addEventListener(type, e => { if (!e.relatedTarget) light(null); });
  document.addEventListener('click', e => { const line = e.target.closest?.(`${BOARD} ${A_LINE}`); if (line) rowOf(endNamed(line.closest(BOARD), line.dataset.id)).querySelector('.title').click(); });

  const SWITCH = `${END} > .tap input:not(:disabled, [aria-disabled=true])`, WAYS = { ArrowDown: 1, ArrowUp: -1 };
  document.addEventListener('keydown', e => {
    const board = WAYS[e.key] && !e.altKey && !e.ctrlKey && !e.metaKey && e.target.matches?.(SWITCH) && e.target.closest(BOARD); if (!board) return;
    const switches = all(SWITCH, board); e.preventDefault(); switches[switches.indexOf(e.target) + WAYS[e.key]]?.focus();
  });

  let pull = null;
  const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); }, letClicksThrough = () => removeEventListener('click', stop, true);
  const keepTheClickAway = () => { addEventListener('click', stop, { capture: true, once: true }); for (const type of ['pointerdown', 'keydown']) addEventListener(type, letClicksThrough, { capture: true, once: true }); };
  const follow = e => {
    if (e.pointerId !== pull.finger) return; const { set, switches, was, first, on } = pull, at = Math.max(0, switches.findLastIndex(each => rowOf(each).getBoundingClientRect().top <= e.clientY)); if (at === first && !pull.isOn) return;
    const [from, to] = [Math.min(at, first), Math.max(at, first)], now = switches.map((_, i) => i >= from && i <= to ? on : was[i]); if (pull.isOn && switches.every((each, i) => each.checked === now[i])) return;
    const board = set.closest(BOARD); pull.isOn = true; pressed.add(board.querySelector(LINES)); switches.forEach((each, i) => { each.checked = now[i]; }); pull.number = PIU.hold(set); lay(board);
  };
  const letGo = e => {
    if (e.pointerId !== pull.finger) return; const { set, switches, was, on, isOn, number } = pull; pull = null; document.removeEventListener('pointermove', follow); for (const type of ['pointerup', 'pointercancel']) document.removeEventListener(type, letGo); if (!isOn) return;
    keepTheClickAway(); set.dispatchEvent(new CustomEvent('switched', { bubbles: true, detail: { ids: switches.filter((each, i) => each.checked !== was[i]).map(each => each.closest(END).dataset.end), on, number } }));
  };
  document.addEventListener('pointerdown', e => {
    const by = e.target.closest?.(`${END} > .tap`)?.querySelector('input'), set = by?.closest('[data-picks]'); if (pull || e.button || !by?.matches(SWITCH) || !set || !rowOf(by) || by.closest('[data-offline]')) return;
    const switches = [...rowOf(by).parentElement.children].map(row => row.querySelector(SWITCH)).filter(Boolean);
    pull = { finger: e.pointerId, set, switches, was: switches.map(each => each.checked), first: switches.indexOf(by), on: !by.checked, isOn: false };
    document.addEventListener('pointermove', follow); for (const type of ['pointerup', 'pointercancel']) document.addEventListener(type, letGo);
  });
})();
