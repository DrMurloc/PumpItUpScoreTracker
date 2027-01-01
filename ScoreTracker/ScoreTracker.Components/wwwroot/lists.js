(() => {
  const NEXT = 'piu-next', FRESH = 30000, PAGER = '.piu-pager', LISTS = 'ol, ul, table, [role=list], .piu-comments', ANSWERS = ['pointerdown', 'keydown', 'wheel', 'touchmove'];
  const carry = way => { try { if (way) sessionStorage.setItem(NEXT, JSON.stringify({ ...way, at: Date.now() })); else sessionStorage.removeItem(NEXT); } catch { } };
  const carried = (() => { try { const way = JSON.parse(sessionStorage.getItem(NEXT)); sessionStorage.removeItem(NEXT); return way && Date.now() - way.at < FRESH ? way : null; } catch { return null; } })();

  let stop = () => { };
  const goTo = (find, reached) => {
    stop(); let at = null; const look = () => { if (at?.isConnected) return; const el = find(); if (!el) return; at = el; reached(el); };
    const seen = new MutationObserver(look), over = setTimeout(() => stop(), FRESH), letGo = () => { stop(); if (at) carry(null); };
    stop = () => { seen.disconnect(); clearTimeout(over); ANSWERS.forEach(type => document.removeEventListener(type, letGo, true)); stop = () => { }; };
    seen.observe(document, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['data-mark', 'data-at', 'data-found', 'class'] });
    ANSWERS.forEach(type => document.addEventListener(type, letGo, { capture: true, passive: true })); look();
  };
  Object.assign(PIU, { carry, carried, goTo });

  const listOf = pager => {
    for (let around = pager; around && around !== document.body; around = around.parentElement) for (let el = around.previousElementSibling; el; el = el.previousElementSibling) { const list = el.matches(LISTS) ? el : el.querySelector(LISTS); if (list) return list; }
    return null;
  };
  const toTheTop = list => {
    list.tabIndex = -1; list.focus({ preventScroll: true }); if (list.scrollHeight > list.clientHeight + 1) list.scrollTo({ top: 0, behavior: 'instant' });
    const { top } = list.getBoundingClientRect(); if (top < 0 || top > innerHeight - 160) list.scrollIntoView({ block: 'start', behavior: 'instant' });
  };
  const turn = (pager, was) => goTo(() => { const now = document.querySelectorAll(PAGER)[pager]; return now && now.dataset.at !== was ? listOf(now) : null; }, toTheTop);
  document.addEventListener('click', e => {
    const to = e.target.closest?.(`${PAGER} > :is(a, button)`); if (!to || !PIU.isPlain(e) || to.matches(':disabled, [aria-disabled=true], [aria-current]')) return;
    const pager = [...document.querySelectorAll(PAGER)].indexOf(to.parentElement), was = to.parentElement.dataset.at; if (to.matches('a')) carry({ pager, was }); turn(pager, was);
  });
  if (carried?.pager >= 0) turn(carried.pager, carried.was);

  const HEAD = '.piu-table thead .sort', ROW = '.piu-tablebox tr[data-href]', ITS_OWN = 'a, button, input, select, textarea, label';
  document.addEventListener('click', e => {
    const box = e.target.closest?.(HEAD)?.closest('.piu-tablebox[data-own] > .scroll'); if (box) box.scrollTop = 0;
    const row = e.target.closest?.(ROW); if (!row || e.defaultPrevented || e.target.closest(ITS_OWN) || String(getSelection())) return;
    const { ctrlKey, metaKey, shiftKey } = e; row.querySelector(':scope > th > a').dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, view: window, ctrlKey, metaKey, shiftKey }));
  });

  const NUMBER = '.piu-table[data-equal] td > button', REACH = .015, NEARLY = .004, NEAR_ROWS = 3, MOST = 5;
  const worth = by => +by.parentElement.dataset.v, numbersIn = within => [...within.querySelectorAll('td > button')], pressedIn = table => table.querySelector('td > button[aria-pressed=true]');
  const made = (name, look, ...inside) => { const el = document.createElement(name); el.className = look; el.append(...inside); return el; }, copied = el => [...el.childNodes].map(node => node.cloneNode(true));
  const one = (by, ...says) => { const cell = by.parentElement, table = by.closest('table'); return made('span', 'one', ...copied(cell.parentElement.cells[0]), ...copied(table.tHead.rows[0].cells[cell.cellIndex].querySelector('.head > :is(.sort, span)')), ...says); };
  const whole = (by, value) => new Intl.NumberFormat(by.closest('[lang]')?.lang || undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value);
  const findEqual = (table, by) => {
    const says = table.closest('.piu-tablebox').querySelector(':scope > .equal'), rows = [...table.tBodies[0].rows], at = by && rows.indexOf(by.closest('tr')), found = [], off = other => Math.abs(worth(other) - worth(by)) / Math.abs(worth(by)) || 0;
    table.toggleAttribute('data-lit', !!by); for (const each of numbersIn(table)) { each.setAttribute('aria-pressed', String(each === by)); each.removeAttribute('data-same'); if (by) each.tabIndex = each === by ? 0 : -1; }
    rows.forEach((row, i) => {
      row.removeAttribute('data-far'); const all = by && i !== at ? numbersIn(row) : []; if (!all.length) return;
      const best = all.reduce((near, each) => off(each) < off(near) ? each : near, all[0]); if (off(best) > REACH) { row.dataset.far = ''; return; }
      best.dataset.same = ''; if (Math.abs(i - at) < NEAR_ROWS || off(best) < NEARLY) found.push(best);
    });
    says.querySelectorAll(':scope > :not([data-rest])').forEach(part => part.remove()); says.querySelector('[data-rest]').hidden = !!by; if (!by) return;
    const clear = made('button', 'piu-btn', made('span', 'label', says.dataset.clear)); clear.type = 'button'; Object.assign(clear.dataset, { kind: 'quiet', size: 'small', local: '', letGo: '' });
    says.append(one(by, whole(by, worth(by))), made('span', 'words', found.length ? `≈ ${says.dataset.words}` : says.dataset.none), ...found.length ? [made('span', 'found', ...found.slice(0, MOST).map(each => one(each, ...copied(each))))] : [], clear);
  };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(NUMBER), clear = e.target.closest?.('.piu-tablebox > .equal [data-let-go]'); if (by) { findEqual(by.closest('table'), by.getAttribute('aria-pressed') === 'true' ? null : by); return; }
    const table = clear?.closest('.piu-tablebox').querySelector('.piu-table'); if (!table) return; const was = pressedIn(table); findEqual(table, null); was?.focus({ preventScroll: true });
  });
  document.addEventListener('keydown', e => {
    const by = e.target.closest?.(NUMBER), way = by && { ArrowLeft: [0, -1], ArrowRight: [0, 1], ArrowUp: [-1, 0], ArrowDown: [1, 0] }[e.key]; if (!way) return;
    const cell = by.parentElement, row = cell.closest('tbody').rows[cell.parentElement.sectionRowIndex + way[0]], to = row?.cells[cell.cellIndex + way[1]]?.querySelector(':scope > button'); if (!to) return;
    e.preventDefault(); by.tabIndex = -1; to.tabIndex = 0; to.focus();
  });
  const changed = new MutationObserver(all => new Set(all.map(({ target }) => (target.closest ? target : target.parentElement)?.closest('.piu-table')).filter(Boolean)).forEach(table => { const by = pressedIn(table); if (by) findEqual(table, by); }));
  PIU.arrives('.piu-table[data-equal] > tbody', body => changed.observe(body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['data-v'] }));

  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-more > .piu-btn'); if (!by || by.matches(':disabled')) return;
    const list = listOf(by.parentElement), had = list?.children.length;
    goTo(() => list?.children.length > had && !by.isConnected && list.children[had], first => {
      if (document.activeElement !== document.body) return; const to = first.querySelector('a[href], button') ?? first;
      if (to === first) first.tabIndex = -1; to.focus({ preventScroll: true });
    });
  });
})();
(() => {
  const BAR = '.piu-listbar', ROW = '.piu-orders > [role=menuitemradio]', OFF = '[data-unfilter]', CHIP = `${BAR} > .on > .chips > .piu-chip`, PANEL = '.piu-dialog[data-filters]', MORE = '.piu-filtermore', SOON = 300;
  const all = (what, within = document) => [...within.querySelectorAll(what)], say = (el, words) => { if (el.firstChild) el.firstChild.nodeValue = words; else el.append(words); }, isLost = () => (document.activeElement ?? document.body) === document.body;

  const keyOf = (row, way) => `${row.dataset.by} ${way}`, wayOn = (row, key) => ['down', 'up'].find(way => keyOf(row, way) === key);
  const paint = (sorts, key) => {
    const menu = sorts.querySelector(':scope > .piu-orders'), rows = all(':scope > [role=menuitemradio]', menu), on = rows.find(row => wayOn(row, key)); if (!on) return;
    for (const row of rows) { const way = wayOn(row, key) ?? row.dataset.first; row.setAttribute('aria-checked', String(row === on)); row.dataset.way = way; say(row.querySelector('small'), row.dataset[way] ?? row.dataset[row.dataset.first]); }
    for (const button of [...all(':scope > .order', sorts), ...all(`.piu-dock .order[popovertarget="${menu.id}"]`)]) {
      say(button.querySelector('.by'), on.querySelector('.by').textContent); say(button.querySelector('.as'), `, ${on.querySelector('small').textContent}`); button.dataset.way = on.dataset.way; button.toggleAttribute('data-turns', !!(on.dataset.down && on.dataset.up));
    }
  };
  PIU.paintOrder = list => { const sorts = list.closest('.sorts'); if (sorts) paint(sorts, list.value); };
  document.addEventListener('click', e => {
    const row = e.target.closest?.(ROW); if (!row) return; const sorts = row.closest('.sorts'), list = sorts.querySelector('select'), { down, up, first, way } = row.dataset, isOn = row.getAttribute('aria-checked') === 'true';
    if (isOn && !(down && up)) { e.preventDefault(); return; } const key = keyOf(row, isOn ? way === 'down' ? 'up' : 'down' : first);
    if (list) { list.value = key; list.dispatchEvent(new Event('change', { bubbles: true })); return; }
    if (!PIU.isPlain(e) || PIU.isFollowed(row)) return; e.preventDefault(); paint(sorts, key); PIU.follow(row);
  });

  const chipsOf = bar => all(':scope > .on > .chips > .piu-chip', bar), onOf = bar => chipsOf(bar).filter(chip => !chip.hidden), openersOf = id => all(`.piu-btn[commandfor="${id}"]`), panelOf = bar => bar.querySelector(':scope > .piu-btn')?.getAttribute('commandfor');
  const count = bar => {
    const { length } = onOf(bar); bar.querySelector(':scope > .on').hidden = !length;
    for (const badge of openersOf(panelOf(bar)).map(button => button.querySelector('.piu-count')).filter(Boolean)) { badge.hidden = !length; say(badge, String(length)); }
  };
  const goBack = chips => { for (const chip of chips) chip.hidden = false; new Set(chips.map(chip => chip.closest(BAR))).forEach(bar => { if (bar) count(bar); }); };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${BAR} > .on :is(${OFF}, [data-unfilter-all])`); if (!by || by.matches('a') && (!PIU.isPlain(e) || PIU.isFollowed(by))) return;
    const bar = by.closest(BAR), chip = by.closest('.piu-chip'), chips = onOf(bar), next = chip && (chips[chips.indexOf(chip) + 1] ?? chips[chips.indexOf(chip) - 1]);
    for (const each of chip ? [chip] : chips) each.hidden = true; count(bar);
    (next?.querySelector(OFF) ?? [...openersOf(panelOf(bar)), ...all('.order', bar)].find(button => button.checkVisibility()))?.focus({ preventScroll: true });
    if (by.matches('a')) { e.preventDefault(); PIU.follow(by); }
  });
  PIU.arrives(CHIP, chip => count(chip.closest(BAR)));
  PIU.afterADrop(() => { const gone = all(`${CHIP}[hidden]`); setTimeout(() => goBack(gone.filter(chip => chip.isConnected)), SOON); });
  addEventListener('pageshow', e => { if (!e.persisted) return; goBack(all(`${CHIP}[hidden]`)); all(`${BAR} > .sorts`).forEach(sorts => { if (sorts.dataset.on) paint(sorts, sorts.dataset.on); }); });

  const KEEPS = '[data-keeps-place]', PRESSED = 'button, label, summary'; let held = null;
  const topOf = el => el.getBoundingClientRect().top, scrollerOf = el => { for (let box = el.parentElement; box; box = box.parentElement) if (/auto|scroll/.test(getComputedStyle(box).overflowY)) return box; return document.scrollingElement; };
  const holdOn = e => { const place = e.target.closest?.(KEEPS), by = place && e.target.closest(PRESSED); held = by && place.contains(by) ? { by, top: topOf(by), scroller: scrollerOf(place) } : null; };
  const putBack = () => { const moved = held?.by.checkVisibility() ? topOf(held.by) - held.top : 0; if (Math.abs(moved) >= 1) held.scroller.scrollTop += moved; };
  PIU.arrives(KEEPS, place => { new MutationObserver(putBack).observe(place, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['data-on', 'hidden', 'open'] }); });
  document.addEventListener('pointerdown', holdOn, true); document.addEventListener('keydown', e => { if ([' ', 'Enter'].includes(e.key)) holdOn(e); else held = null; }, true);
  for (const type of ['wheel', 'touchmove']) document.addEventListener(type, () => { held = null; }, { capture: true, passive: true });

  const WHILE_IT_FILLS = 1000, staysInView = field => {
    const grows = new ResizeObserver(() => field.scrollIntoView({ block: 'start' })), stop = () => grows.disconnect(); grows.observe(field); setTimeout(stop, WHILE_IT_FILLS);
    for (const type of ['pointerdown', 'wheel', 'keydown']) addEventListener(type, stop, { capture: true, once: true, passive: true });
  };
  const bring = (panel, { fieldOf, fieldAt: block = 'nearest' }) => {
    const field = panel.querySelector(`[data-field="${CSS.escape(fieldOf)}"]`), more = field?.closest('details'); if (!field) return false; if (more) more.open = true;
    field.scrollIntoView({ block }); if (more && block === 'start') staysInView(field); field.removeAttribute('data-lit'); void field.offsetWidth; field.dataset.lit = ''; (field.querySelector('input:checked') ?? field.querySelector('input, select, button'))?.focus({ preventScroll: true }); return true;
  };
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-field-of]'), panel = by && document.getElementById(by.getAttribute('commandfor')); if (!panel) return;
    requestAnimationFrame(() => {
      if (bring(panel, by.dataset) || !panel.open) return;
      const waits = new MutationObserver(() => { if (!panel.open || bring(panel, by.dataset)) waits.disconnect(); }); waits.observe(panel, { subtree: true, childList: true, attributes: true, attributeFilter: ['open'] });
    });
  });
  document.addEventListener('close', e => { if (e.target.matches?.(PANEL) && (isLost() || e.target.contains(document.activeElement))) openersOf(e.target.id).find(button => button.checkVisibility())?.focus({ preventScroll: true }); }, true);
  document.addEventListener('click', e => { const by = e.target.closest?.(`${PANEL} > .foot > [data-unfilter-all]`); if (by) by.parentElement.lastElementChild.focus({ preventScroll: true }); });

  const FIELDS = '.piu-field, .piu-check, .piu-seg', isSet = box => box.type === 'checkbox' ? box.checked : box.type === 'radio' ? box.checked && box !== box.closest(FIELDS).querySelector('input') : box.type === 'range' ? box.value !== (box.dataset.thumb === 'from' ? box.min : box.max) : box.matches('select') ? box.selectedIndex > 0 : box.value !== '';
  const countMore = more => {
    const { length } = all(FIELDS, more).filter(field => !field.parentElement.closest(FIELDS) && (field.querySelector('.picks > .piu-chip') || all('input, select, textarea', field).some(isSet))), badge = more.querySelector(':scope > summary > .piu-count');
    badge.hidden = !length; say(badge, String(length));
  };
  PIU.arrives(MORE, more => { countMore(more); new MutationObserver(() => requestAnimationFrame(() => countMore(more))).observe(more, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-on', 'data-picks', 'data-drawings', 'data-put'] }); });
  for (const type of ['input', 'change']) document.addEventListener(type, e => { const more = e.target.closest?.(MORE); if (more) countMore(more); });

  let left = null; const gone = new MutationObserver(() => { if (left.by.isConnected) return; const { place } = left; left = null; gone.disconnect(); if (isLost()) PIU.goOn(place); });
  document.addEventListener('click', e => { const by = e.target.closest?.('.piu-empty > .piu-actions > button'); if (!by) return; left = { by, place: PIU.standing(by) }; gone.observe(document, { subtree: true, childList: true }); });
})();
