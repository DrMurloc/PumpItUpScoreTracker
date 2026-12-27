(() => {
  const NEXT = 'piu-next', FRESH = 30000, PAGER = '.piu-pager', LISTS = 'ol, ul, table, [role=list]', ANSWERS = ['pointerdown', 'keydown', 'wheel', 'touchmove'];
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
  const isPlain = e => e.button === 0 && !e.ctrlKey && !e.metaKey && !e.shiftKey && !e.altKey;
  const A_FRAME = 300, NO_FRAMES = 60; let followed = null, isLeaving = false;
  const follow = link => {
    let isOver = false; const go = () => { if (isOver) return; isOver = true; followed = link; link.click(); followed = null; isLeaving = true; };
    requestAnimationFrame(() => setTimeout(go)); setTimeout(go, isLeaving ? NO_FRAMES : A_FRAME);
  };
  const isFollowed = link => link === followed, isOnItsWay = () => isLeaving;
  addEventListener('pageshow', () => { isLeaving = false; });
  Object.assign(PIU, { carry, carried, goTo, isPlain, follow, isFollowed, isOnItsWay });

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
    const to = e.target.closest?.(`${PAGER} > :is(a, button)`); if (!to || !isPlain(e) || to.matches(':disabled, [aria-disabled=true], [aria-current]')) return;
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
