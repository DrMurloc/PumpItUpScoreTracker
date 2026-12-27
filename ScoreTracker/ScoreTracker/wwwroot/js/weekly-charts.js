(() => {
  const DECK = '[data-deck=week]', MENU_IS_OPEN = '[data-panel=open][aria-expanded=true]', HIGH_ENOUGH = 28, ASIDE = 14, SAME_PRESS = 60, LIT = 1500, PICKS = ['who', 'community'], WEEK = 'week';
  const byId = id => document.getElementById(id), all = byId('wk-all'), unseen = byId('wk-unseen'), overThePage = () => [all, unseen].find(sheet => sheet?.open);
  const bar = document.querySelector('.wk-bar'), boards = document.querySelector(`.wk-boards > ${DECK}`), given = new URL(location.href);
  const page = document.querySelector('.wk-page'), who = page.querySelector('.wk-who'), groups = JSON.parse(who?.dataset.groups ?? '[]'), chips = [...who?.querySelectorAll('a.piu-chip') ?? []];
  const tabs = [...page.querySelectorAll('.wk-line .piu-tabs > a')], panes = [...page.querySelectorAll('[data-pane]')], tabOf = link => new URL(link.href).searchParams.get('tab') ?? WEEK, lastWeek = page.querySelector('.wk-last');
  let live = null, open = boards?.dataset.open, picked = chips.findIndex(chip => chip.hasAttribute('aria-current')), tab = panes.find(pane => !pane.hidden)?.dataset.pane ?? WEEK, written;
  window.weeklyCharts = { register(piece) { live = piece; document.documentElement.setAttribute('data-week-ready', ''); } };

  const withPick = at => {
    const pick = picked < 0 ? null : new URL(chips[picked].href).searchParams;
    for (const name of PICKS) if (pick?.has(name)) at.searchParams.set(name, pick.get(name)); else at.searchParams.delete(name);
    return at;
  };
  const addressOf = chart => {
    const at = withPick(new URL(location.href)); at.hash = ''; at.searchParams.delete('pool'); if (chart) at.searchParams.set('chart', chart);
    if (tab === WEEK) at.searchParams.delete('tab'); else at.searchParams.set('tab', tab); return at.href;
  };
  const isWritten = () => { const [now, should] = [location.href, addressOf(written)].map(address => new URL(address).searchParams); return ['chart', 'tab', ...PICKS].every(name => now.get(name) === should.get(name)); };
  const write = () => {
    written = open; const address = addressOf(open), { piuDialog } = history.state ?? {};
    history.replaceState(piuDialog === undefined ? null : { ...history.state, piuDialog: address }, '', address);
  };
  const show = chart => { open = chart; for (const part of document.querySelectorAll(DECK)) part.dataset.open = chart; };
  if (/^#(daily|history)$/.test(given.hash) && byId('week-daily')) show('daily');
  const turn = to => {
    if (to === tab) return; tab = to; for (const pane of panes) pane.hidden = pane.dataset.pane !== to;
    for (const link of tabs) if (tabOf(link) === to) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current');
    scrollTo(0, 0); write();
  };
  const isForUnseen = given.searchParams.get('pool') === '1'; if (open || isForUnseen) write();
  document.addEventListener('chartopened', e => { if (!e.target.matches(DECK)) return; open = e.detail.open; turn(WEEK); if (!overThePage()) write(); });
  for (const sheet of [all, unseen]) sheet?.addEventListener('close', () => { if (open !== written) write(); });
  addEventListener('popstate', e => {
    if (document.querySelector(MENU_IS_OPEN) || written === undefined || isWritten()) return;
    e.stopImmediatePropagation(); history.replaceState(null, '', addressOf(written)); const sheet = overThePage(); if (sheet) sheet.close(); else history.back();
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
    if (!row) return; row.scrollIntoView({ block: 'nearest', behavior: 'instant' });
    row.dataset.lit = ''; setTimeout(() => { row.removeAttribute('data-lit'); }, LIT); (row.querySelector('a.piu-player') ?? row.closest('.lies').querySelector('h2 a')).focus({ preventScroll: true });
  };
  const goTo = news => {
    const to = new URL(news.href), chart = to.searchParams.get('chart'); show(chart); turn(WEEK);
    requestAnimationFrame(() => light(byId(`week-${chart}`).querySelectorAll('.piu-board > .row')[to.hash.slice(1)]));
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
  bar?.addEventListener('pointerdown', e => { pull = e.button ? null : { id: e.pointerId, x: e.clientX, y: e.clientY }; });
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
    const at = what => e.target.closest?.(`.wk-page ${what}`), by = at('[data-walk]'), record = at('[data-record]'), news = at('.piu-news [data-chart]'), name = at('.piu-openboard h2 > .name');
    if (at('[data-everyone]') && PIU.isPlain(e)) { e.preventDefault(); pick(0); chips[0].focus({ preventScroll: true }); }
    if (news && PIU.isPlain(e)) { e.preventDefault(); goTo(news); } else if (at(`${DECK} .key`)) turn(WEEK);
    if (by) walk(by.dataset.walk); else if (at('#wk-all .key')) all.close();
    if (!live) return;
    if (record) live.invokeMethodAsync('OpenRecord', record.dataset.record, record.dataset.daily !== undefined);
    else if (at('[data-rotate]')) live.invokeMethodAsync('OpenRotate');
    else if (name && !e.defaultPrevented && !(e.ctrlKey || e.metaKey || e.shiftKey || e.altKey)) { e.preventDefault(); live.invokeMethodAsync('OpenChart', name.closest('[data-chart]').dataset.chart); }
  });
})();
