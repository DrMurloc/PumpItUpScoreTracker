(() => {
  const MAP = '.piu-lightmap', PRESSED = `${MAP} [data-of]`, NOWHERE = '', { watch, draw: redraw, pick, inksOf, fit, shine, ring, dot, spread, yoursOf, write } = PIU.lights;
  const ACROSS = 660, OPENS = 420, RINGS = 1300, FLIES = 1100, NEAR = 30, SOON = 1200, SAME = .05, states = new WeakMap(), $ = (within, what) => within.querySelector(what);
  const of = map => states.get(map) ?? states.set(map, { plans: new Map(), shapes: new Map(), figures: new Map(), nodes: [], dots: [], gone: [], faint: [], wires: [], near: 0, frame: 0, flight: null, ping: null, you: map.dataset.you ?? NOWHERE }).get(map);
  const isAsleep = map => map.closest('[data-offline]') && !map.closest('[data-local]');

  const pen = document.createElement('canvas').getContext('2d'), widths = new Map(); let family = '', digit = 0;
  const wide = (words, px, weight = 600) => {
    const key = `${weight} ${words}`; let at = widths.get(key);
    if (at === undefined) { pen.font = `${weight} 20px ${family}`; at = Math.max(...words.split('\n').map(line => pen.measureText(line).width)) / 20; widths.set(key, at); } return at * px;
  };
  const wideOf = (figure, px) => { const digits = figure.replace(/\D/g, '').length; return wide(figure.replace(/\d/g, ''), px, 700) + digits * digit * px; };
  const measureDigit = () => {
    const probe = Object.assign(document.createElement('span'), { textContent: '0' }); probe.style.cssText = `position:absolute;visibility:hidden;font:700 20px ${family};font-variant-numeric:tabular-nums`; document.body.append(probe); digit = probe.getBoundingClientRect().width / 20; probe.remove();
  };

  const read = map => {
    const levels = new Map(), byKey = new Map(), foot = new Map(), { you } = map.dataset;
    for (const list of map.querySelectorAll(':scope > .places')) {
      const { level, states } = list.dataset;
      levels.set(level, { key: level, list, hasStates: states !== undefined, places: [...list.querySelectorAll(':scope > li')].map(spot => {
        const { dataset } = spot, button = $(spot, '[data-of]'), [across, down] = dataset.at.split(' ').map(Number), { of: key = NOWHERE, name, notset } = button?.dataset ?? {}, [lights, bright, lit] = ['lights', 'bright', 'lit'].map(what => +(button?.dataset[what] ?? 0));
        return { key, level, button, name, letters: dataset.letters ?? button.dataset.letters, across, down, lights, bright, lit, isNotSet: notset !== undefined, isYou: key !== NOWHERE && key === you, inside: null };
      }) });
    }
    for (const { places } of levels.values()) for (const place of places) if (place.button) { place.inside = levels.get(place.key) ?? null; byKey.set(place.key, place); }
    for (const button of map.querySelectorAll(':scope > .row [data-of]')) foot.set(button.dataset.of, { key: button.dataset.of, button, homes: button.dataset.homes === undefined ? null : new Map(Object.entries(JSON.parse(button.dataset.homes))) });
    return { levels, byKey, foot };
  };
  const leavesOf = place => place.inside ? place.inside.places.filter(({ lights }) => lights) : [place], litIn = place => leavesOf(place).reduce((all, { bright, lit }) => all + bright + lit, 0);
  const lightOf = ({ bright, lit }, i) => i < bright ? 2 : i < bright + lit ? 1 : 0;
  const homesIn = (one, place) => leavesOf(place).reduce((all, { key }) => all + (one.homes.get(key) ?? 0), 0);

  const lying = places => {
    const one = side => { const at = places.map(place => place[side]), low = Math.min(...at), high = Math.max(...at), by = [...at].sort((a, b) => a - b); return at.map(x => .45 * (x - low) / (high - low || 1) + .55 * (by.indexOf(x) + by.lastIndexOf(x)) / 2 / Math.max(1, by.length - 1)); };
    const across = one('across'), down = one('down'); return new Map(places.map((place, i) => [place, [.07 + .86 * across[i], .06 + .88 * down[i]]]));
  };

  const inHeaps = leaves => {
    const all = leaves.reduce((sum, { lights }) => sum + lights, 0), size = Math.sqrt(all) * 1.25, lies = lying(leaves);
    const heaps = leaves.map(leaf => { const r = .56 * Math.sqrt(leaf.lights) + .34, [across, down] = lies.get(leaf); return { leaf, r, x: across * size * 1.12 - r, y: down * size * .92 - r }; });
    for (let turn = 0; turn < 500; turn++) {
      for (const heap of heaps) { heap.x += (size * .56 - heap.x - heap.r) * .012; heap.y += (size * .46 - heap.y - heap.r) * .012; }
      for (let i = 0; i < heaps.length; i++) for (let j = i + 1; j < heaps.length; j++) {
        const a = heaps[i], b = heaps[j], dx = a.x + a.r - b.x - b.r || .01, dy = a.y + a.r - b.y - b.r || .01, far = Math.hypot(dx, dy), over = a.r + b.r + .55 - far; if (over <= 0) continue;
        const gives = b.r * b.r / (a.r * a.r + b.r * b.r); a.x += dx / far * over * gives; a.y += dy / far * over * gives; b.x -= dx / far * over * (1 - gives); b.y -= dy / far * over * (1 - gives);
      }
    }
    return heaps.flatMap(({ leaf, r, x, y }) => Array.from({ length: leaf.lights }, (_, i) => { const [dx, dy] = spread(i); return { leaf, i, x: x + r + dx, y: y + r + dy }; }));
  };
  const inOneHeap = leaves => leaves.flatMap(leaf => Array.from({ length: leaf.lights }, (_, i) => ({ leaf, i }))).sort((a, b) => lightOf(b.leaf, b.i) - lightOf(a.leaf, a.i)).map((light, at) => { const [x, y] = spread(at); return { ...light, x, y }; });
  const onAMat = leaf => { const each = Math.max(4, Math.ceil(Math.sqrt(leaf.lights * 2.2))); return Array.from({ length: leaf.lights }, (_, i) => ({ leaf, i, x: i % each, y: Math.floor(i / each) })); };
  const shapeOf = (map, place) => {
    const leaves = leavesOf(place), key = `${place.key} ${leaves.map(leaf => `${leaf.key} ${leaf.lights}`).join()}`, known = of(map).shapes.get(key); if (known) return known;
    const lights = place.isNotSet ? onAMat(place) : place.inside && !place.inside.hasStates ? inHeaps(leaves) : inOneHeap(leaves);
    const [left, right, top, bottom] = [Math.min(0, ...lights.map(({ x }) => x)), Math.max(0, ...lights.map(({ x }) => x)), Math.min(0, ...lights.map(({ y }) => y)), Math.max(0, ...lights.map(({ y }) => y))];
    const shape = { lights: lights.map(({ leaf, i, x, y }) => ({ key: leaf.key, i, x: x - (left + right) / 2, y: y - (top + bottom) / 2 })), wide: right - left, high: bottom - top }; of(map).shapes.set(key, shape); return shape;
  };

  const settle = (all, wide, high, gap, most) => {
    const boxes = all.map(({ x, y, w, h, tx = 0, ty = 0, isHeld = false }) => ({ x, y, w, h, tx, ty, isHeld, size: Math.sqrt(w * h) })), handBack = left => { boxes.forEach(({ x, y }, i) => Object.assign(all[i], { x, y })); return left; };
    const across = (a, b) => Math.min(a.x + a.w, b.x + b.w) - Math.max(a.x, b.x), down = (a, b) => Math.min(a.y + a.h, b.y + b.h) - Math.max(a.y, b.y);
    for (let turn = 0; turn < most; turn++) {
      const pull = turn < most * .35 ? .05 * (1 - turn / most / .35) : 0; let isTight = false;
      if (pull) for (const box of boxes) if (!box.isHeld) { box.x += (box.tx - box.w / 2 - box.x) * pull; box.y += (box.ty - box.h / 2 - box.y) * pull; }
      for (let i = 0; i < boxes.length; i++) for (let j = i + 1; j < boxes.length; j++) {
        const a = boxes[i], b = boxes[j], aside = across(a, b) + gap; if (aside <= 0) continue; const under = down(a, b) + gap; if (under <= 0 || a.isHeld && b.isHeld) continue; if (Math.min(aside, under) > gap + .6) isTight = true;
        const gives = a.isHeld ? 0 : b.isHeld ? 1 : b.size / (a.size + b.size), isLoose = !pull && (i * 7 + j * 13 + turn) % 9 === 0, isSide = !isLoose && aside < under * 1.1, by = isLoose ? Math.min(5, under * .5) : (isSide ? aside : under) * .6;
        const held = a.isHeld ? a : b.isHeld ? b : null, inland = held && (isSide ? held.x < 10 ? 1 : 0 : held.y < 10 ? 1 : -1) * (held === b ? 1 : -1);
        const way = inland || (isSide ? Math.sign(a.x + a.w / 2 - b.x - b.w / 2) : Math.sign(a.y + a.h / 2 - b.y - b.h / 2)) || 1, push = way * by; if (isSide) { a.x += push * gives; b.x -= push * (1 - gives); } else { a.y += push * gives; b.y -= push * (1 - gives); }
      }
      for (const box of boxes) if (!box.isHeld) { box.x = Math.max(2, Math.min(wide - box.w - 2, box.x)); box.y = Math.max(0, Math.min(high - box.h, box.y)); }
      if (!isTight && !pull) return handBack(0);
    }
    let left = 0; for (let i = 0; i < boxes.length; i++) for (let j = i + 1; j < boxes.length; j++) left += Math.max(0, Math.min(across(boxes[i], boxes[j]), down(boxes[i], boxes[j]))); return handBack(left);
  };

  const inTwo = (name, px) => {
    if (wide(name, px) < 120) return name; const gaps = [...name.matchAll(/ /g)].map(({ index }) => index), at = gaps.sort((a, b) => Math.abs(a - name.length / 2) - Math.abs(b - name.length / 2))[0]; return at === undefined ? name : `${name.slice(0, at)}\n${name.slice(at + 1)}`;
  };
  const waitingAt = (map, level) => { const by = $(map, ':scope > .waiting'); return by && (level === NOWHERE || by.dataset.also === level) ? by : null; };
  const planning = function* (map, { key: level, hasStates, places }, W, H) {
    const { figures } = of(map), waits = waitingAt(map, level);
    const isIn = level !== NOWHERE, isSmall = W < 480, isWide = W > 700 && H > 420, least = isSmall ? 34 : 40, peopled = places.filter(({ button }) => button), mat = peopled.find(({ isNotSet }) => isNotSet), isFirst = hasStates && peopled.length === 1;
    const own = places.filter(place => place !== mat), at = isIn ? lying(own) : new Map(own.map(place => [place, [place.across, place.down]])), way = waits && { w: Math.ceil(waits.offsetWidth), h: 46 };
    const hidden = waits?.hidden; if (hidden) { waits.hidden = false; way.w = Math.ceil(waits.offsetWidth); waits.hidden = true; }
    let best = { left: Infinity }, was = Infinity;
    for (let pitch = isIn ? isWide ? hasStates ? 9 : 11 : 7.4 : isWide ? 10.5 : isSmall ? 6.2 : 7; pitch > 3; pitch *= .93) {
      const boxes = [...at].map(([place, [across, down]]) => {
        if (!place.button) return { letters: place.letters, w: isSmall ? 17 : isFirst ? 32 : 24, h: isSmall ? 12 : 16, tx: across * W, ty: down * H };
        const shape = shapeOf(map, place), few = place.lights, px = isIn ? hasStates ? isWide ? 14 : 13 : isWide ? 16 : isSmall ? few < 6 ? 12.5 : 14 : 14 : few < 9 ? 13 : isWide ? 21 : isSmall ? 17 : 18, isFull = !hasStates || W > 560;
        const name = !isFull ? place.letters : isIn || W > 700 ? place.name : inTwo(place.name, px), label = px * 1.24 + (name.includes('\n') ? px * 1.05 : 0), figure = figures.get(place.key);
        return { place, shape, px, name, label, isFull, w: Math.max(least, shape.wide * pitch + 9, wide(`${name}${figure ? ` ${figure}` : ''}`, px) + 6), h: Math.max(least, shape.high * pitch + 9 + label), tx: across * W, ty: down * H, r: Math.max(shape.wide, shape.high) * pitch / 2 + 2 };
      });
      let foot = 4;
      if (isIn) boxes.push({ isHeld: true, isBack: true, x: 0, y: 0, w: 88, h: 46 });
      if (mat) {
        const shape = shapeOf(map, mat), px = isWide ? 15 : 13, by = isFirst ? isWide ? 1.7 : 1.35 : 1, w = Math.max(76, wide(`${mat.name} 999`, px) + 14, shape.wide * pitch * by + 22), h = shape.high * pitch * by + 22 + px * 1.24;
        const box = { place: mat, shape, px, by, name: mat.name, label: px * 1.24 + 5, isFull: true, isHeld: true, x: foot, y: H - h - 2, w, h, r: 0 };
        for (const other of boxes) if (!other.isHeld && other.tx < foot + w + 12 && other.ty > H - h - 14) other.ty = H - h - 14 - other.h / 2; boxes.push(box); foot += w + 6;
        if (way) { const isOver = foot + way.w > W - 2; boxes.push({ ...way, waits, isHeld: true, x: isOver ? 4 : foot, y: isOver ? box.y - way.h - 4 : H - way.h - 2 }); }
      } else if (way) boxes.push({ ...way, waits, tx: W * .36, ty: H * .5 });
      for (const box of boxes) if (!box.isHeld) { box.x = box.tx - box.w / 2; box.y = box.ty - box.h / 2; }
      const left = settle(boxes, W, H, isWide ? 5 : 2, hasStates ? 700 : 900); if (left < best.left) best = { boxes, left, pitch }; if (left < 2 || Math.abs(left - was) < SAME) break; was = left; yield;
    }
    return best;
  };
  const planFor = (map, level, W, H) => {
    const { plans } = of(map), id = [level.key, W, H, waitingAt(map, level.key)?.textContent, ...level.places.map(({ key, name, lights }) => `${key} ${name} ${lights}`)].join('|');
    if (!plans.has(id)) plans.set(id, { steps: planning(map, level, W, H), best: null }); return plans.get(id);
  };
  const goOn = plan => { plan.best = plan.steps.next().value ?? null; };
  const planOf = (...all) => { const plan = planFor(...all); while (!plan.best) goOn(plan); return plan.best; };

  const over = (a, b) => Math.max(0, Math.min(a.x + a.w, b.x + b.w) - Math.max(a.x, b.x)) * Math.max(0, Math.min(a.y + a.h, b.y + b.h) - Math.max(a.y, b.y));
  const sizeOf = map => {
    const legend = $(map, ':scope > .legend'), list = $(map, ':scope > .places:not([hidden])'), W = list.clientWidth, H = list.clientHeight, isLined = W < 480 || H < 400;
    map.toggleAttribute('data-lined', isLined); legend.removeAttribute('data-two'); const isTwo = isLined && legend.scrollWidth > W + 1; legend.toggleAttribute('data-two', isTwo); return { W, H: H - (isTwo ? 34 : isLined ? 18 : 0) };
  };
  const placeLegend = map => {
    const legend = $(map, ':scope > .legend'), { W, H, nodes, faint } = of(map); if (map.dataset.lined !== undefined) { legend.style.cssText = `top:${H}px`; return; }
    const w = legend.offsetWidth, h = legend.offsetHeight; let best = null;
    for (let y = 0; y <= H - h; y += 6) for (let x = 4; x <= W - w - 4; x += 6) {
      const hit = [...nodes, ...faint].reduce((sum, box) => sum + over({ x: x - 3, y: y - 1, w: w + 6, h: h + 2 }, box), 0), score = hit * 400 + Math.hypot(x + w / 2 - W * .45, (y + h / 2 - H * .85) * .8); if (!best || score < best.score) best = { x, y, score, hit };
    }
    legend.style.cssText = best && best.hit < w * h * .04 ? `left:${best.x}px;top:${best.y}px` : 'left:0;top:0;visibility:hidden';
  };
  const lay = (map, now, level) => {
    const s = of(map), { W, H } = sizeOf(map), plan = planOf(map, level, W, H), row = $(map, ':scope > .row'); Object.assign(s, { W, H, far: row.offsetTop + row.offsetHeight }); s.x = fit($(map, ':scope > canvas'), W, s.far);
    s.nodes = plan.boxes.filter(({ place, waits }) => place || waits).map(box => ({ ...box, place: box.place && now.byKey.get(box.place.key), warm: 0, heat: 0, cx: box.x + box.w / 2, cy: box.y + (box.h - (box.label ?? 0)) / 2 + 1 })); s.faint = plan.boxes.filter(({ letters }) => letters);
    s.fixed = plan.boxes.filter(({ isBack, waits, place }) => isBack || waits || place?.isNotSet);
    for (const { waits, place, x, y, w, h, px } of s.nodes) if (waits) { waits.style.left = `${x}px`; waits.style.top = `${y}px`; s.from = { x: x + 14, y: y + h / 2 }; } else place.button.style.cssText = `left:${x}px;top:${y}px;width:${w}px;height:${h}px;font-size:${px}px`;
    s.dots = s.nodes.filter(({ place }) => place).flatMap(node => node.shape.lights.map(({ key, i, x, y }) => {
      const by = plan.pitch * (node.by ?? 1), leaf = now.byKey.get(key); return { id: `${key} ${i}`, leaf, i, node, x: node.cx + x * by, y: node.cy + y * by, size: Math.min(2, by / 5.2), light: 0, to: 0, shows: 1, showsTo: 1, isYou: leaf.isYou && i === yoursOf(leaf.lights) };
    })).sort((a, b) => a.isYou - b.isYou);
    placeLegend(map);
  };

  const label = (map, now, one) => {
    const { W, nodes, fixed } = of(map), line = 4;
    const all = nodes.filter(({ place }) => place).map(node => {
      const { place } = node, count = one ? homesIn(one, place) : 0, { figure = '', said } = place.button.dataset; return { node, place, isFull: node.isFull, count, figure: one ? count ? `${count}` : '' : figure, said: one ? one.button.dataset.from.replace('{0}', () => count) : said };
    });
    const box = each => {
      const { node: { cx, x, y, w, h, px, name, isHeld, label: high }, place, figure } = each, words = each.isFull ? name : place.letters; each.w = wide(words, px) + (each.isFull ? 0 : words.length * px * .02) + (figure ? wideOf(figure, px) + 4 : 0); each.h = words.includes('\n') ? high : px * 1.24;
      each.edge = isHeld ? '' : each.slides ?? (x < 12 || cx - each.w / 2 < 2 ? 'left' : x + w > W - 12 || cx + each.w / 2 > W - 2 ? 'right' : ''); each.x = each.edge === 'left' ? x : each.edge === 'right' ? x + w - each.w : cx - each.w / 2; each.y = y + h - each.h; each.words = words;
    };
    const touch = (a, b) => { const apart = b.node ? 8 : 0; return a.x < b.x + b.w + apart && b.x < a.x + a.w + apart && a.y < b.y + b.h - line && b.y < a.y + a.h - line; }; all.forEach(box);
    const free = all.filter(({ place }) => !place.isNotSet), pairs = free.flatMap((a, i) => [...free.slice(i + 1), ...fixed].map(b => [a, b])), smaller = some => some.reduce((a, b) => b.place.lights < a.place.lights ? b : a);
    const mend = change => { for (let isDone = false; !isDone;) { isDone = true; for (const pair of pairs) if (touch(...pair)) for (const each of change(...pair)) { box(each); isDone = false; } } };
    mend((...pair) => { const full = pair.filter(({ node, isFull }) => node && isFull); return full.length ? [Object.assign(smaller(full), { isFull: false })] : []; });
    const hasRoom = ({ node: { x, w }, w: own }, to) => to === 'right' ? x + w - own >= 0 : x + own <= W;
    mend((a, b) => [[a, a.x < b.x ? 'right' : 'left'], [b, a.x < b.x ? 'left' : 'right']].filter(([each, to]) => each.node && !each.edge && hasRoom(each, to)).map(([each, slides]) => Object.assign(each, { slides })));
    mend((a, b) => { const loud = [a, b].filter(({ node, figure }) => node && figure); return loud.length && Math.min(a.x + a.w, b.x + b.w) > Math.max(a.x, b.x) ? [Object.assign(smaller(loud), { figure: '' })] : []; });
    for (const { node, place: { button, inside, key }, isFull, edge, count, figure, said, words } of all) {
      write($(button, '.name'), words); write($(button, 'b'), figure); write($(button, '.said'), said); button.dataset.edge = edge; button.toggleAttribute('data-short', !isFull); button.toggleAttribute('data-shines', one ? count > 0 : !!button.dataset.figure); button.toggleAttribute('data-out', one !== null && !count);
      if (!inside) button.setAttribute('aria-pressed', String(key === of(map).picked));
    }
  };

  const aim = (map, now, one) => {
    const s = of(map), spot = s.nodes.find(({ place }) => place?.key === s.picked), tint = one && getComputedStyle(one.button).getPropertyValue('--c').trim();
    for (const each of s.dots) {
      const { leaf, i, node, isYou } = each, its = one ? one.homes.get(leaf.key) ?? 0 : 0, isIts = Math.floor((i + 1) * its / leaf.lights) > Math.floor(i * its / leaf.lights);
      each.to = isYou ? 0 : isIts ? .45 : lightOf(leaf, i); each.showsTo = one ? isIts ? 1 : .13 : spot && node !== spot ? .34 : 1; each.tint = isIts ? tint : undefined;
    }
    for (const node of s.nodes) if (node.place) { const lit = litIn(node.place), bright = leavesOf(node.place).reduce((all, leaf) => all + leaf.bright, 0); node.heat = !lit || one || node.place.isNotSet ? 0 : Math.min(.5, .1 + lit / node.place.lights * .42 + bright * .012) * (spot && node !== spot ? .3 : 1); }
  };
  const tie = (map, now, isStill) => {
    const s = of(map), one = now.foot.get(s.picked); s.wires = []; if (!one) return; const from = $(one.button, '.piu-lightdisc, .orb').getBoundingClientRect(), at = map.getBoundingClientRect(), start = performance.now() - (isStill || PIU.calm() ? OPENS : 0);
    const x0 = Math.max(4, Math.min(s.W - 4, from.left + from.width / 2 - at.left)), y0 = from.top - at.top + 2, color = one.homes ? getComputedStyle(one.button).getPropertyValue('--c').trim() : s.ink.week;
    for (const { place, cx: x1, y, h } of s.nodes) {
      const many = !place ? 0 : one.homes ? homesIn(one, place) : litIn(place), y1 = Math.min(y + h, s.H); if (many) s.wires.push({ x0, y0, x1, y1, color, start, line: one.homes ? Math.min(3, .8 + many * .08) : Math.min(2, .8 + many * .03), alpha: one.homes ? .75 : .34, length: Math.hypot(x1 - x0, y1 - y0) * 1.5 });
    }
  };
  const beside = (map, { x, y }) => {
    const { W, nodes } = of(map), size = 34;
    return [[0, -1], [1, -.4], [-1, -.4], [0, 1], [1, .5], [-1, .5]].map(([a, b], i) => {
      const at = { x: Math.max(size / 2 + 2, Math.min(W - size / 2 - 2, x + a * (size / 2 + 9))), y: y + b * (size / 2 + 9) }, box = { x: at.x - size / 2, y: at.y - size / 2, w: size, h: size };
      return { ...at, cost: (at.y < size / 2 ? 9e3 : 0) + i * 12 + nodes.reduce((sum, node) => sum + (node.place ? over(box, { ...node, y: node.y + node.h - 18, h: 18 }) + over(box, node) * .12 : 0), 0) };
    }).reduce((a, b) => b.cost < a.cost ? b : a);
  };
  const standFace = (map, isNew) => {
    const s = of(map), face = $(map, ':scope > .face'), { by } = face.dataset, light = by && (s.dots.find(({ leaf, i }) => leaf.key === by && !i) ?? s.dots.find(({ node }) => node.place.key === by)); face.toggleAttribute('data-stands', !!light); if (!light) return;
    const { x, y } = beside(map, light.trip ? { x: light.trip.x1, y: light.trip.y1 } : light); face.style.left = `${x}px`; face.style.top = `${y}px`; if (isNew && !s.flight && !s.picked && map.dataset.day === undefined && !PIU.calm()) s.ping = { x: light.x, y: light.y, start: performance.now(), color: s.ink.day };
  };

  const paint = (map, t) => {
    const { x, W, H, far, ink, near, faint, nodes, wires, gone, dots, flight, level, isFirst, ping, isComing } = of(map); x.clearRect(0, 0, W, far);
    const by = 1 + near * .9, r = W * .5 * by; x.strokeStyle = ink.line; x.lineWidth = 1; x.globalAlpha = .055;
    for (const size of [.34, .68, 1]) { x.beginPath(); x.ellipse(W / 2, H / 2, r * size, H * .52 * by, 0, 0, 7); x.stroke(); }
    for (const down of [.18, .5, .82]) { x.beginPath(); x.ellipse(W / 2, H / 2 + H * (down - .5) * by, r * Math.sqrt(1 - (down * 2 - 1) ** 2), H * .035 * by, 0, 0, Math.PI); x.stroke(); }
    if (faint.length) { x.font = `600 ${(W < 480 ? 11 : 13) + (isFirst ? W < 480 ? 2 : 4 : 0)}px ${family}`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = ink.rest; x.globalAlpha = (isFirst ? .95 : .62) * near; for (const { letters, x: left, y, w, h } of faint) x.fillText(letters, left + w / 2, y + h / 2); }
    for (const { warm, r: wide, cx, cy } of nodes) { const on = warm * (flight ? flight.eased : 1); if (on > .01) shine(x, ink.week, { x: cx, y: cy }, wide * 1.7 + 14, on); }
    for (const { x0, y0, x1, y1, color, start, line, alpha, length } of wires) {
      const done = Math.max(0, Math.min(1, (t - start) / OPENS)), mid = (y0 + y1) / 2; x.strokeStyle = color; x.globalAlpha = alpha; x.lineWidth = line; x.setLineDash([length * done, length]); x.beginPath(); x.moveTo(x0, y0); x.bezierCurveTo(x0, mid, x1, mid, x1, y1); x.stroke(); x.setLineDash([]);
    }
    x.globalAlpha = 1; for (const each of gone) dot(x, each, ink); for (const each of dots) if (!each.isYou || !isComing) dot(x, each, ink);
    if (ping) { const done = Math.max(0, t - ping.start) / RINGS; if (done < 1) { x.globalAlpha = 1 - done; ring(x, ping.color, ping, 4 + 22 * (1 - (1 - done) ** 3), 1.5); x.globalAlpha = 1; } }
  };
  const step = (map, t) => {
    const s = of(map), { flight } = s, fast = PIU.calm() ? 1 : .2; s.frame = 0; if (!map.isConnected) return;
    if (flight) {
      flight.start ??= performance.now(); const done = Math.min(1, Math.max(0, t - flight.start) / ACROSS), eased = done < .5 ? 4 * done ** 3 : 1 - (2 - 2 * done) ** 3 / 2; flight.eased = eased; s.near = flight.from + (flight.to - flight.from) * eased;
      for (const each of [...s.dots, ...s.gone]) if (each.trip) { const { x0, x1, y0, y1, r0, r1, comes } = each.trip; each.x = x0 + (x1 - x0) * eased; each.y = y0 + (y1 - y0) * eased; each.size = r0 + (r1 - r0) * eased; if (comes !== undefined) each.shows = comes ? eased : 1 - Math.min(1, eased * 1.6); }
      if (done === 1) land(map);
    }
    if (s.ping && t - s.ping.start >= RINGS) s.ping = null; let isMoving = !!s.flight || !!s.ping || s.wires.some(({ start }) => t - start < OPENS);
    for (const each of s.dots) if (Math.abs(each.to - each.light) > .01 || Math.abs(each.showsTo - each.shows) > .01) { each.light += (each.to - each.light) * fast; if (each.trip?.comes === undefined) each.shows += (each.showsTo - each.shows) * fast; isMoving = true; } else [each.light, each.shows] = [each.to, each.showsTo];
    for (const node of s.nodes) if (Math.abs(node.heat - node.warm) > .004) { node.warm += (node.heat - node.warm) * fast; isMoving = true; }
    paint(map, t); if (isMoving) wake(map);
  };
  const wake = map => { const s = of(map); s.frame ||= requestAnimationFrame(t => step(map, t)); };
  const land = map => { const s = of(map); s.dots.forEach(each => { delete each.trip; }); s.gone = []; s.flight = null; map.removeAttribute('data-flies'); };

  const fly = (map, was, from, to) => {
    const s = of(map), had = new Map(was.dots.map(each => [each.id, each])), hub = was.nodes.find(({ place }) => place?.key === to) ?? null, home = s.nodes.find(({ place }) => place?.key === from) ?? null, whole = { cx: s.W / 2, cy: s.H / 2 };
    const away = ({ x, y }, { cx, cy }, by) => ({ x: cx + (x - cx) * by, y: cy + (y - cy) * by }), stay = new Set(s.dots.map(({ id }) => id));
    for (const each of s.dots) { const one = had.get(each.id), start = one ?? { ...away(each, home ?? hub ?? whole, 2.6), size: each.size }; each.trip = { x0: start.x, y0: start.y, x1: each.x, y1: each.y, r0: start.size, r1: each.size, comes: one ? undefined : true }; Object.assign(each, { x: start.x, y: start.y, light: one?.light ?? 0, shows: one?.shows ?? 0 }); }
    s.gone = was.dots.filter(({ id }) => !stay.has(id)).map(each => { const end = away(each, hub ?? whole, 3); return { ...each, trip: { x0: each.x, y0: each.y, x1: end.x, y1: end.y, r0: each.size, r1: each.size * 1.8, comes: false } }; });
    s.flight = { from: s.near, to: to === NOWHERE ? 0 : 1, eased: 0 }; map.setAttribute('data-flies', ''); map.removeAttribute('data-lands'); void map.offsetWidth; map.setAttribute('data-lands', '');
  };
  const carry = (s, was) => {
    const had = new Map(was.dots.map(each => [each.id, each])), warm = new Map(was.nodes.map(({ place, warm }) => [place?.key, warm]));
    for (const each of s.dots) { const one = had.get(each.id); if (one) Object.assign(each, { light: one.light, shows: one.shows }); } for (const node of s.nodes) node.warm = warm.get(node.place?.key) ?? 0;
  };
  const only = (buttons, on) => buttons.forEach(b => { b.tabIndex = b === on ? 0 : -1; }), stops = list => [...list.querySelectorAll('[data-of]')], stopIn = list => $(list, '[data-of][tabindex="0"]') ?? $(list, '[data-of]');

  const goalOf = (map, now, to) => {
    const [level, picked] = to === null ? [] : to.includes('\n') ? to.split('\n') : now.byKey.get(to)?.inside ? [to] : [now.byKey.get(to)?.level ?? of(map).level, to];
    return [now.levels.has(level) ? level : NOWHERE, now.byKey.has(picked) || now.foot.has(picked) ? picked : NOWHERE];
  };
  const show = (map, to) => {
    const s = of(map); if (!s.isReady || !map.clientWidth) return; const now = read(map), [level, picked] = goalOf(map, now, to), isNew = s.level === undefined, isOther = !isNew && s.level !== level, from = s.level, was = { nodes: s.nodes, dots: s.dots }, own = s.dots.find(({ isYou }) => isYou);
    for (const { key, button } of now.byKey.values()) if (!s.figures.has(key)) s.figures.set(key, button.dataset.figure ?? ''); for (const [key, { list }] of now.levels) list.hidden = key !== level;
    const waits = $(map, ':scope > .waiting'), goal = now.levels.get(level), peopled = goal.places.filter(({ button }) => button), one = now.foot.get(picked); Object.assign(s, { level, picked, ink: inksOf(map), isFirst: goal.hasStates && peopled.length === 1 });
    $(map, ':scope > .back').hidden = $(map, '[data-back]').hidden = level === NOWHERE; if (waits) waits.hidden = waitingAt(map, level) !== waits; map.toggleAttribute('data-picked', picked !== NOWHERE); map.style.setProperty('--its', one?.homes ? getComputedStyle(one.button).getPropertyValue('--c') : 'var(--lit)');
    if (own) s.from = own.trip ? { x: own.trip.x1, y: own.trip.y1 } : { x: own.x, y: own.y };
    const start = s.from, laid = [level, map.clientWidth, goal.list.clientHeight, map.dataset.you, waits?.textContent, waits?.hidden, ...[...now.levels.values()].flatMap(({ places }) => places.map(({ key, name, lights }) => `${key} ${name} ${lights}`))].join('|'), isMoved = laid !== s.laid;
    if (isMoved) { lay(map, now, goal); land(map); s.laid = laid; if (isOther && !PIU.calm()) fly(map, was, from, level); else { carry(s, was); s.near = level === NOWHERE ? 0 : 1; } }
    else for (const each of s.dots) each.leaf = now.byKey.get(each.leaf.key), each.node.place = now.byKey.get(each.node.place.key);
    const lit = one?.homes ? one : null; label(map, now, lit); aim(map, now, lit); tie(map, now, !isOther && s.tied === picked); s.tied = picked; if (isNew || isOther && PIU.calm()) for (const each of s.dots) [each.light, each.shows] = [each.to, each.showsTo];
    for (const [key, { button }] of now.foot) { const { figure = '', said } = button.dataset; write($(button, 'b'), figure); write($(button, '.said'), said); button.toggleAttribute('data-shines', figure !== ''); button.setAttribute('aria-pressed', String(key === picked)); }
    const faces = $(map, ':scope > .face'), face = faces.firstElementChild; standFace(map, face && face !== s.face); s.face = face; only(peopled.map(({ button }) => button), stopIn(goal.list)); map.setAttribute('data-laid', ''); wake(map);
    const { you = NOWHERE } = map.dataset; if (you !== s.you) { s.you = you; if (!isNew && now.byKey.has(you)) queueMicrotask(() => comeHome(map, you, start)); } if (isMoved) ahead(map);
  };

  const tell = (map, level, picked) => pick(map, `${level}\n${picked}`, { to: picked || null, inside: level || null });
  const inView = map => { const { top } = map.getBoundingClientRect(); if (top < 60) scrollBy({ top: top - 70, behavior: PIU.calm() ? 'instant' : 'smooth' }); };
  const enter = (map, level) => {
    const s = of(map), from = s.level; tell(map, level, read(map).foot.get(s.picked)?.homes ? s.picked : NOWHERE);
    const list = map.querySelector(`:scope > .places:not([hidden])`), came = level === NOWHERE && stops(list).find(b => b.dataset.of === from); if (came) only(stops(list), came); stopIn(list)?.focus({ preventScroll: true }); inView(map);
  };
  const press = (map, key) => {
    const { level, picked } = of(map), now = read(map), place = now.byKey.get(key); if (place?.inside) { enter(map, key); return; }
    if (now.foot.get(key)?.homes === null && level !== NOWHERE) { enter(map, NOWHERE); return; } tell(map, level, key === picked ? NOWHERE : key);
    if (now.foot.has(key)) { const row = $(map, ':scope > .row'), b = now.foot.get(key).button; only(stops(row), b); b.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' }); }
  };
  const comeHome = (map, key, start) => {
    const s = of(map), now = read(map), { level } = now.byKey.get(key); if (level !== s.level) tell(map, level, NOWHERE); const light = s.dots.find(({ isYou }) => isYou); if (!light) return; const spark = $(map, ':scope > .fly');
    const end = light.trip ? { x: light.trip.x1, y: light.trip.y1 } : { x: light.x, y: light.y }, from = start ?? { x: s.W / 2, y: s.H };
    const isThere = () => { spark.hidden = true; s.isComing = false; if (!map.isConnected || s.you !== key) return; if (!PIU.calm()) s.ping = { ...end, start: performance.now(), color: s.ink.you }; tell(map, level, key); wake(map); if (document.activeElement === document.body) now.byKey.get(key).button.focus({ preventScroll: true }); };
    if (PIU.calm()) { isThere(); return; } s.isComing = true; spark.hidden = false; wake(map);
    spark.animate([{ left: `${from.x}px`, top: `${from.y}px`, scale: 1.6 }, { left: `${(from.x + end.x) / 2}px`, top: `${Math.min(from.y, end.y) - 40}px`, scale: 2.2, offset: .5 }, { left: `${end.x}px`, top: `${end.y}px`, scale: 1 }], { duration: FLIES, easing: 'cubic-bezier(.4,0,.2,1)' }).finished.then(isThere, () => {});
  };

  const whenIdle = window.requestIdleCallback ?? (work => setTimeout(work, 200));
  const ahead = map => {
    const s = of(map); clearTimeout(s.soon); s.soon = setTimeout(() => {
      const next = [...read(map).levels.values()].map(level => planFor(map, level, s.W, s.H)), work = () => { while (next[0]?.best) next.shift(); if (!next.length || !map.isConnected) return; goOn(next[0]); whenIdle(work); }; whenIdle(work);
    }, SOON);
  };

  let sizes = null;
  PIU.arrives(MAP, map => {
    sizes ??= new ResizeObserver(all => all.forEach(({ target }) => redraw(target))); sizes.observe(map);
    $(map, ':scope > .row').addEventListener('scroll', () => { const s = of(map); if (s.wires.length) { tie(map, read(map), true); wake(map); } }, { passive: true });
    family ||= getComputedStyle($(map, ':scope > .back')).fontFamily; const ready = () => { if (!digit) measureDigit(); of(map).isReady = true; redraw(map); }; document.fonts.load(`600 14px ${family}`).then(() => document.fonts.load(`700 14px ${family}`)).then(ready, ready);
  });
  watch(MAP, show, ['data-lights', 'data-bright', 'data-lit', 'data-figure', 'data-said', 'data-name', 'data-homes', 'data-earned', 'data-day', 'data-you', 'data-by', 'data-also']);

  document.addEventListener('click', e => {
    const map = e.target.closest?.(MAP); if (!map || isAsleep(map)) return; const b = e.target.closest('button'); if (b?.matches('.back')) { enter(map, NOWHERE); return; } if (b) { if (b.dataset.of !== undefined) press(map, b.dataset.of); return; }
    const list = e.target.closest('.places'); if (!list) return; const { left, top } = list.getBoundingClientRect(), x = e.clientX - left, y = e.clientY - top, far = box => Math.hypot(Math.max(box.x - x, 0, x - box.x - box.w), Math.max(box.y - y, 0, y - box.y - box.h));
    const nearest = of(map).nodes.filter(({ place }) => place).reduce((a, b) => !a || far(b) < far(a) ? b : a, null); if (nearest && far(nearest) < NEAR) press(map, nearest.place.key);
  });
  document.addEventListener('keydown', e => {
    const from = e.target.closest?.(PRESSED), way = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] }[e.key]; if (!from || !way) return; const map = from.closest(MAP), row = from.closest('.row'); let to;
    if (row) { const all = stops(row).sort((a, b) => a.offsetLeft - b.offsetLeft); to = all[all.indexOf(from) + way[0]]; if (way[1]) return; }
    else {
      const all = of(map).nodes.filter(({ place }) => place), at = all.find(({ place }) => place.button === from);
      to = all.filter(node => node !== at).map(node => { const dx = node.cx - at.cx, dy = node.cy - at.cy, on = dx * way[0] + dy * way[1]; return { button: node.place.button, on, far: on + (Math.abs(dx * way[1]) + Math.abs(dy * way[0])) * 2 }; }).filter(({ on }) => on > 4).sort((a, b) => a.far - b.far)[0]?.button;
    }
    e.preventDefault(); if (!to) return; only(stops(row ?? from.closest('.places')), to); to.focus();
  });
  document.addEventListener('keydown', e => {
    if (e.key !== 'Escape' || e.defaultPrevented || document.querySelector('dialog[open], .piu-float:popover-open') || e.target.matches?.('input, textarea, select')) return; const map = e.target.closest?.(MAP) ?? document.querySelector(MAP); if (!map || isAsleep(map)) return;
    const { level, picked } = of(map); if (picked) { const b = [...map.querySelectorAll('[data-of]')].find(each => each.dataset.of === picked); tell(map, level, NOWHERE); b?.focus({ preventScroll: true }); } else if (level) enter(map, NOWHERE);
  });
})();
