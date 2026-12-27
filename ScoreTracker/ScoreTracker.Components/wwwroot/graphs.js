(() => {
  const CARD = '.piu-graphcard', PLOT = '.plot', FRAME = '.piu-graph .frame', all = (what, within) => [...within.querySelectorAll(what)], cardOf = el => el?.closest?.(CARD) ?? null, stopsOf = card => all(`${PLOT} [data-stop]`, card);
  const made = (name, look, ...inside) => { const el = document.createElement(name); if (look) el.className = look; el.append(...inside); return el; }, copied = el => [...el.childNodes].map(node => node.cloneNode(true));
  const chosen = new WeakMap();
  const rowOf = (card, at) => { const rows = all('.numbers tbody tr', card); return card.dataset.newest === undefined ? rows[at] : rows.at(-1 - at); };
  const keysOf = card => all('.keys > [data-s]', card), isAway = key => key.getAttribute('aria-pressed') === 'false';
  const columnsOf = card => { const keys = keysOf(card); return keys.length ? keys.filter(key => !isAway(key)).map(key => ({ at: +key.dataset.s, key })) : [{ at: 1 }]; };
  let finger = null;

  const rest = card => { if (!card) return; card.removeAttribute('data-reading'); for (const held of all('[data-held]', card)) held.removeAttribute('data-held'); };
  const say = (card, at) => {
    const row = rowOf(card, at), plot = card.querySelector(PLOT); if (!row || plot.getAttribute('role') !== 'slider') return;
    const words = columnsOf(card).map(({ at: column, key }) => `${key ? `${key.textContent} ` : ''}${row.cells[column].textContent}`);
    plot.setAttribute('aria-valuenow', at + 1); plot.setAttribute('aria-valuetext', [row.cells[0].textContent, ...words].join(', '));
  };
  const show = (card, at) => {
    const row = rowOf(card, at), stop = stopsOf(card)[at]; if (!row || !stop || stop.dataset.held !== undefined) return;
    const read = columnsOf(card).map(({ at: column, key }) => {
      const part = made('span', '', ...key ? [key.querySelector('.mark').cloneNode(true), made('span', 'n', `${key.textContent} `)] : [], made('b', '', ...copied(row.cells[column]))); part.dataset.s = column; return part;
    });
    card.querySelector('.read').replaceChildren(made('b', 'at', ...copied(row.cells[0])), ...read);
    rest(card); stop.dataset.held = ''; card.dataset.reading = ''; say(card, at);
  };
  const nearest = (card, x, y) => {
    let best = 0, least = Infinity;
    stopsOf(card).forEach((stop, i) => { const at = stop.getBoundingClientRect(), far = Math.max(at.left - x, 0, x - at.right) + 4 * Math.max(at.top - y, 0, y - at.bottom); if (far <= least) [least, best] = [far, i]; });
    return best;
  };
  const under = target => cardOf(target?.closest?.(FRAME)), readAt = (card, e) => show(card, nearest(card, e.clientX, e.clientY)), isMouse = e => e.pointerType === 'mouse';

  document.addEventListener('pointermove', e => { const card = under(e.target); if (!card) return; if (!isMouse(e)) finger = card; readAt(card, e); });
  document.addEventListener('pointerout', e => { const card = isMouse(e) && under(e.target); if (card && under(e.relatedTarget) !== card) rest(card); });
  document.addEventListener('pointerup', e => { const card = !isMouse(e) && under(e.target); if (card) { finger = card; readAt(card, e); } });
  document.addEventListener('pointerdown', e => { if (finger && under(e.target) !== finger) { rest(finger); finger = null; } });
  document.addEventListener('pointercancel', e => rest(under(e.target)));

  document.addEventListener('focusin', e => {
    const card = cardOf(e.target.closest?.(PLOT)); if (!card) return; const at = stopsOf(card).indexOf(e.target);
    if (at >= 0) show(card, at); else if (e.target.matches(`${PLOT}[role=slider]:focus-visible`)) show(card, e.target.getAttribute('aria-valuenow') - 1);
  });
  document.addEventListener('focusout', e => { const card = cardOf(e.target.closest?.(PLOT)); if (card !== finger) rest(card); });
  document.addEventListener('keydown', e => {
    const plot = e.target.closest?.(PLOT), card = cardOf(plot); if (!card || e.altKey || e.ctrlKey || e.metaKey) return; if (e.key === 'Escape') { rest(card); return; }
    if (plot.getAttribute('role') !== 'slider') return;
    const stops = stopsOf(card), at = plot.getAttribute('aria-valuenow') - 1, tops = stops.slice(0, 2).map(stop => stop.getBoundingClientRect().top), lies = tops[1] > tops[0] + 2;
    const to = { ArrowRight: at + 1, ArrowLeft: at - 1, ArrowUp: lies ? at - 1 : at + 1, ArrowDown: lies ? at + 1 : at - 1, PageUp: at + 10, PageDown: at - 10, Home: 0, End: stops.length - 1 }[e.key]; if (to === undefined) return;
    e.preventDefault(); show(card, Math.max(0, Math.min(stops.length - 1, to)));
  });
  document.addEventListener('keydown', e => {
    const bar = e.target.closest?.(`${PLOT}[role=group] [data-arrow]`), way = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1, Home: -Infinity, End: Infinity }[e.key]; if (!bar || !way || e.altKey || e.ctrlKey || e.metaKey) return;
    const bars = all('[data-arrow]', bar.closest(PLOT)); e.preventDefault(); bars[Math.max(0, Math.min(bars.length - 1, bars.indexOf(bar) + way))].focus();
  });

  document.addEventListener('click', e => e.target.closest?.(`${PLOT}[role=group] button[data-arrow]`)?.focus({ preventScroll: true }));

  const settle = card => {
    const keys = keysOf(card), held = stopsOf(card).findIndex(stop => stop.dataset.held !== undefined), plot = card.querySelector(`${PLOT}[role=slider]`);
    if (keys.every(isAway)) for (const key of keys) key.setAttribute('aria-pressed', 'true');
    if (held >= 0) { rest(card); show(card, held); } else if (plot) say(card, Math.min(plot.getAttribute('aria-valuenow'), stopsOf(card).length) - 1);
  };
  PIU.arrives(`${CARD} .read`, read => settle(cardOf(read)));
  PIU.arrives(`${CARD} .keys > button`, key => { const card = cardOf(key), was = chosen.get(card)?.get(key.textContent); if (was) key.setAttribute('aria-pressed', was); queueMicrotask(() => settle(card)); });

  document.addEventListener('click', e => {
    const turn = e.target.closest?.(`${CARD} [data-turn]`), key = e.target.closest?.(`${CARD} .keys > button`), card = cardOf(turn ?? key); if (!card) return;
    if (turn) {
      const toNumbers = card.dataset.as !== 'table'; rest(card); if (toNumbers) card.dataset.as = 'table'; else card.removeAttribute('data-as');
      const box = turn.closest('[popover]'); if (box?.matches(':popover-open')) box.hidePopover(); card.querySelector(toNumbers ? '.back' : '[data-how]').focus({ preventScroll: true }); return;
    }
    key.setAttribute('aria-pressed', String(isAway(key))); settle(card);
    chosen.set(card, new Map(keysOf(card).map(each => [each.textContent, each.getAttribute('aria-pressed')])));
  });
})();
