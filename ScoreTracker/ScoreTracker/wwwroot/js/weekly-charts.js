(() => {
  const DECK = '[data-deck=week]', MENU_IS_OPEN = '[data-panel=open][aria-expanded=true]', HIGH_ENOUGH = 28, ASIDE = 14, SAME_PRESS = 60, LIT = 1500, PICKS = ['who', 'community'], WEEK = 'week', MONTH = 'month', COMBINED = 'Combined', FAR = 48;
  const byId = id => document.getElementById(id), all = byId('wk-all'), unseen = byId('wk-unseen'), overThePage = () => [all, unseen].find(sheet => sheet?.open);
  const bar = document.querySelector('.wk-bar'), boards = document.querySelector(`.wk-boards > ${DECK}`), given = new URL(location.href);
  const page = document.querySelector('.wk-page'), who = page.querySelector('.wk-who'), groups = JSON.parse(who?.dataset.groups ?? '[]'), chips = [...who?.querySelectorAll('a.piu-chip') ?? []];
  const tabs = [...page.querySelectorAll('.wk-line .piu-tabs > a')], panes = [...page.querySelectorAll('[data-pane]')], tabOf = link => new URL(link.href).searchParams.get('tab') ?? WEEK, isOf = (pane, to) => pane.dataset.pane.split(' ').includes(to), lastWeek = page.querySelector('.wk-last');
  const month = page.querySelector('.wk-month'), months = [...page.querySelectorAll('[data-deck=month]')], monthKeys = [...months[0]?.querySelectorAll('.key') ?? []], monthOpen = () => monthKeys.findIndex(key => key.getAttribute('aria-selected') === 'true');
  const root = document.documentElement;
  let live = null, form = null, { recorded } = page.dataset, open = boards?.dataset.open, picked = chips.findIndex(chip => chip.hasAttribute('aria-current')), tab = WEEK, ofTheMonth = monthOpen(), written; const drawnFor = picked;
  for (const link of tabs) if (link.hasAttribute('aria-current')) tab = tabOf(link);
  window.weeklyCharts = {
    register(piece) { live = piece; root.setAttribute('data-week-ready', ''); },
    openFolder: () => (open === 'daily' ? unseen.dataset.daily : open)?.replace(/-\d+$/, ''),
    records(piece) { form = piece; root.setAttribute('data-record-ready', ''); if (recorded) piece.invokeMethodAsync('Say', recorded); recorded = ''; },
    readAgain() { history.replaceState(history.state, '', addressOf(open)); setTimeout(() => location.reload()); },
    recorded(what) { const at = new URL(addressOf(open)); at.searchParams.set('recorded', what); history.replaceState(history.state, '', at.href); setTimeout(() => location.reload()); }
  };

  const withPick = at => {
    const pick = picked < 0 ? null : new URL(chips[picked].href).searchParams;
    for (const name of PICKS) if (pick?.has(name)) at.searchParams.set(name, pick.get(name)); else at.searchParams.delete(name);
    return at;
  };
  const addressOf = chart => {
    const at = withPick(new URL(location.href)); at.hash = ''; for (const once of ['pool', 'recorded']) at.searchParams.delete(once); if (chart) at.searchParams.set('chart', chart);
    if (tab === WEEK) at.searchParams.delete('tab'); else at.searchParams.set('tab', tab);
    const type = tab === MONTH ? monthKeys[ofTheMonth].dataset.key : COMBINED; if (type === COMBINED) at.searchParams.delete('type'); else at.searchParams.set('type', type); return at.href;
  };
  const isWritten = () => { const [now, should] = [location.href, addressOf(written)].map(address => new URL(address).searchParams); return ['chart', 'tab', 'type', ...PICKS].every(name => now.get(name) === should.get(name)); };
  const write = () => {
    written = open; const address = addressOf(open), { piuDialog } = history.state ?? {};
    history.replaceState(piuDialog === undefined ? null : { ...history.state, piuDialog: address }, '', address);
  };
  const show = chart => { open = chart; for (const part of document.querySelectorAll(DECK)) part.dataset.open = chart; };
  if (/^#(daily|history)$/.test(given.hash) && byId('week-daily')) show('daily');
  const bringTheMonth = () => { for (const kept of page.querySelectorAll('[data-pane=month] > template')) { const pane = kept.parentElement; kept.replaceWith(kept.content.cloneNode(true)); if (picked !== drawnFor) PIU.narrow(pane, groups[picked].id); showTheMonths(); } };
  const showTheMonths = () => { for (const part of page.querySelectorAll('[data-board]')) part.hidden = part.dataset.board !== monthKeys[ofTheMonth].dataset.key; };
  const turn = to => {
    if (to === tab) return; tab = to; if (to === MONTH) bringTheMonth(); for (const pane of panes) pane.hidden = !isOf(pane, to);
    for (const link of tabs) if (tabOf(link) === to) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current');
    scrollTo(0, 0); write();
  };
  if (given.hash === '#monthly' && month) turn(MONTH);
  const isForUnseen = given.searchParams.get('pool') === '1'; if (open || isForUnseen) write();
  document.addEventListener('chartopened', e => { if (!e.target.matches(DECK)) return; open = e.detail.open; turn(WEEK); if (!overThePage()) write(); });
  for (const sheet of [all, unseen]) sheet?.addEventListener('close', () => { if (open !== written) write(); });
  addEventListener('popstate', e => {
    if (document.querySelector(MENU_IS_OPEN) || written === undefined || isWritten()) return;
    e.stopImmediatePropagation(); history.replaceState(null, '', addressOf(written)); const sheet = overThePage(); if (sheet) sheet.close(); else history.back();
  });

  if (month) new MutationObserver(() => {
    const by = monthOpen() - ofTheMonth; if (!by) return; ofTheMonth += by; showTheMonths(); write(); if (!PIU.calm()) month.animate([{ translate: `${Math.sign(by) * 24}px 0`, opacity: .4 }, { translate: '0 0', opacity: 1 }], { duration: 170, easing: 'cubic-bezier(.2,.8,.2,1)' });
  }).observe(months[0], { subtree: true, attributeFilter: ['aria-selected'] });
  let flick = null;
  month?.addEventListener('pointerdown', e => { flick = e.pointerType === 'mouse' || !e.isPrimary ? null : { x: e.clientX, y: e.clientY }; });
  month?.addEventListener('pointerup', e => {
    if (!flick || !e.isPrimary) return; const by = flick.x - e.clientX, isFlick = Math.abs(by) > FAR && Math.abs(by) > 1.5 * Math.abs(e.clientY - flick.y), next = isFlick ? monthKeys[ofTheMonth + Math.sign(by)] : null; flick = null;
    if (next) for (const deck of months) deck.dataset.open = next.dataset.key;
  });

  const latest = page.querySelector('.wk-latest'), older = latest?.querySelector('[data-older]'), wholeWeek = latest?.querySelector('[data-whole-week]');
  const fold = () => {
    if (!wholeWeek) return; const waits = older.querySelector('template'); older.hidden = !wholeWeek.hidden; if (older.hidden || !waits) return;
    waits.replaceWith(waits.content.cloneNode(true)); PIU.narrow(older, groups[picked]?.id ?? '');
  };
  wholeWeek?.addEventListener('click', () => {
    wholeWeek.removeAttribute('data-whose'); wholeWeek.hidden = true; fold(); const next = [...older.querySelectorAll('li a')].find(link => link.checkVisibility());
    for (const day of older.querySelectorAll('[data-goes-on]')) { older.previousElementSibling.querySelector('section:last-child > ul').append(...day.querySelectorAll('li')); day.remove(); }
    next?.focus({ preventScroll: true });
  });
  const light = row => {
    if (!row) return; row.style.position = 'static'; row.scrollIntoView({ block: 'nearest', behavior: 'instant' }); row.style.position = '';
    row.dataset.lit = ''; setTimeout(() => { row.removeAttribute('data-lit'); }, LIT); (row.querySelector('a.piu-player') ?? row.closest('.lies').querySelector('h2 a')).focus({ preventScroll: true });
  };
  const goTo = news => {
    const to = new URL(news.href), chart = to.searchParams.get('chart'); show(chart); turn(WEEK);
    requestAnimationFrame(() => light(byId(`week-${chart}`).querySelectorAll('.piu-board > .row')[to.hash.slice(1)]));
  };
  history.scrollRestoration = recorded === undefined ? 'auto' : 'manual';
  if (recorded !== undefined) addEventListener('DOMContentLoaded', () => requestAnimationFrame(() => light(byId(`week-${open}`).querySelector('.piu-board > .row[data-mark=you]:not(.pinned)'))));
  const goToCounted = (link, e) => {
    const chart = new URL(link.href).searchParams.get('chart'); if (!chart && !live) return; e.preventDefault();
    if (chart) { show(chart); turn(WEEK); } else live.invokeMethodAsync('OpenChart', link.dataset.chart);
  };
  page.addEventListener('pointerup', e => { if (!e.button && e.target.closest('.wk-side .lines, .wk-bar .piu-activity')) turn(WEEK); });

  const pick = at => {
    if (at < 0 || at === picked) return; picked = at; const { id, opens, title } = groups[at];
    for (const chip of chips) if (chip === chips[at]) chip.setAttribute('aria-current', 'true'); else chip.removeAttribute('aria-current');
    PIU.narrow(page, id); fold(); for (const link of [...tabs, lastWeek]) if (link) link.href = withPick(new URL(link.href)).href; all.querySelector('.piu-h2').textContent = title;
    if (opens && bar.querySelector('.key[aria-selected=true]').dataset.is === 'off') show(opens);
    write();
  };
  who?.addEventListener('click', e => { const chip = e.target.closest('a.piu-chip'); if (!chip || !PIU.isPlain(e)) return; e.preventDefault(); pick(chips.indexOf(chip)); });

  unseen.addEventListener('openchanged', e => {
    if (e.detail.open) queueMicrotask(() => { const at = new URL(location.href); at.searchParams.set('pool', '1'); history.replaceState(history.state, '', at.href); });
  });
  if (isForUnseen) addEventListener('DOMContentLoaded', () => document.querySelector('[data-asks=wk-unseen]').click());

  const weeks = document.querySelector('.wk-weeks'), picker = weeks.querySelector('select');
  picker.addEventListener('change', () => location.assign(withPick(new URL(weeks.dataset.weeks.split(' ')[picker.selectedIndex], location.href)).href));
  addEventListener('pageshow', () => { picker.value = picker.querySelector('[data-on]').value; });

  const hush = () => {
    const keep = e => { e.preventDefault(); e.stopPropagation(); }; addEventListener('click', keep, { capture: true, once: true });
    setTimeout(() => removeEventListener('click', keep, true), SAME_PRESS);
  };
  let pull = null;
  bar?.addEventListener('pointerdown', e => { pull = e.button || tab === MONTH ? null : { id: e.pointerId, x: e.clientX, y: e.clientY }; });
  document.addEventListener('pointermove', e => {
    if (pull?.id !== e.pointerId || pull.isUp) return;
    if (Math.abs(e.clientX - pull.x) > ASIDE) pull = null; else pull.isUp = pull.y - e.clientY > HIGH_ENOUGH;
  });
  document.addEventListener('pointerup', e => { const isUp = pull?.id === e.pointerId && pull.isUp; pull = null; if (isUp) { hush(); setTimeout(() => all.showModal()); } });
  document.addEventListener('pointercancel', () => { pull = null; });

  for (const link of tabs) link.addEventListener('click', e => { if (!PIU.isPlain(e)) return; e.preventDefault(); turn(tabOf(link)); });

  const walk = by => {
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: by, bubbles: true, cancelable: true }));
    boards.querySelector(`.lies[data-pos=now] [data-walk=${by}]`).focus({ preventScroll: true });
  };
  document.addEventListener('click', e => {
    const at = what => e.target.closest?.(`.wk-page ${what}`), by = at('.wk-boards [data-walk]'), record = at('[data-record]'), news = at('.piu-news [data-chart]'), counted = at('.wk-counts a'), name = at('.piu-openboard h2 > .name');
    if (at('[data-everyone]') && PIU.isPlain(e)) { e.preventDefault(); pick(0); chips[0].focus({ preventScroll: true }); }
    if (counted && PIU.isPlain(e)) goToCounted(counted, e); else if (news && PIU.isPlain(e)) { e.preventDefault(); goTo(news); } else if (at(`${DECK} .key`)) turn(WEEK);
    if (by) walk(by.dataset.walk); else if (at('#wk-all .key')) all.close();
    if (record) form?.invokeMethodAsync('Open', record.dataset.record, record.dataset.daily !== undefined);
    if (!live) return;
    if (at('[data-rotate]')) live.invokeMethodAsync('OpenRotate');
    else if (name && !e.defaultPrevented && !(e.ctrlKey || e.metaKey || e.shiftKey || e.altKey)) { e.preventDefault(); live.invokeMethodAsync('OpenChart', name.closest('[data-chart]').dataset.chart); }
  });
})();
