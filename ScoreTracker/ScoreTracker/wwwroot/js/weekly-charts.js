(() => {
  const DECK = '[data-deck=week]', MENU_IS_OPEN = '[data-panel=open][aria-expanded=true]', HIGH_ENOUGH = 28, ASIDE = 14, SAME_PRESS = 60, PICKS = ['who', 'community'];
  const byId = id => document.getElementById(id), all = byId('wk-all'), unseen = byId('wk-unseen'), overThePage = () => [all, unseen].find(sheet => sheet?.open);
  const bar = document.querySelector('.wk-bar'), boards = document.querySelector(`.wk-boards > ${DECK}`), given = new URL(location.href);
  const page = document.querySelector('.wk-page'), who = page.querySelector('.wk-who'), groups = JSON.parse(who?.dataset.groups ?? '[]'), chips = [...who?.querySelectorAll('a.piu-chip') ?? []];
  let live = null, open = boards?.dataset.open, picked = chips.findIndex(chip => chip.hasAttribute('aria-current')), written;
  window.weeklyCharts = { register(piece) { live = piece; document.documentElement.setAttribute('data-week-ready', ''); } };

  const withPick = at => {
    const pick = picked < 0 ? null : new URL(chips[picked].href).searchParams;
    for (const name of PICKS) if (pick?.has(name)) at.searchParams.set(name, pick.get(name)); else at.searchParams.delete(name);
    return at;
  };
  const addressOf = chart => { const at = withPick(new URL(location.href)); at.hash = ''; at.searchParams.delete('pool'); if (chart) at.searchParams.set('chart', chart); return at.href; };
  const isWritten = () => { const [now, should] = [location.href, addressOf(written)].map(address => new URL(address).searchParams); return ['chart', ...PICKS].every(name => now.get(name) === should.get(name)); };
  const write = () => {
    written = open; const address = addressOf(open), { piuDialog } = history.state ?? {};
    history.replaceState(piuDialog === undefined ? null : { ...history.state, piuDialog: address }, '', address);
  };
  const show = chart => { open = chart; for (const part of document.querySelectorAll(DECK)) part.dataset.open = chart; };
  if (/^#(daily|history)$/.test(given.hash) && byId('week-daily')) show('daily');
  const isForUnseen = given.searchParams.get('pool') === '1'; if (open || isForUnseen) write();
  document.addEventListener('chartopened', e => { if (!e.target.matches(DECK)) return; open = e.detail.open; if (!overThePage()) write(); });
  for (const sheet of [all, unseen]) sheet?.addEventListener('close', () => { if (open !== written) write(); });
  addEventListener('popstate', e => {
    if (document.querySelector(MENU_IS_OPEN) || written === undefined || isWritten()) return;
    e.stopImmediatePropagation(); history.replaceState(null, '', addressOf(written)); const sheet = overThePage(); if (sheet) sheet.close(); else history.back();
  });

  const pick = at => {
    if (at < 0 || at === picked) return; picked = at; const { id, opens, title } = groups[at];
    for (const chip of chips) if (chip === chips[at]) chip.setAttribute('aria-current', 'true'); else chip.removeAttribute('aria-current');
    PIU.narrow(page, id); all.querySelector('.piu-h2').textContent = title;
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

  const walk = by => {
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: by, bubbles: true, cancelable: true }));
    boards.querySelector(`.lies[data-pos=now] [data-walk=${by}]`).focus({ preventScroll: true });
  };
  document.addEventListener('click', e => {
    const at = what => e.target.closest?.(`.wk-page ${what}`), by = at('[data-walk]'), record = at('[data-record]'), name = at('.piu-openboard h2 > .name');
    if (at('[data-everyone]') && PIU.isPlain(e)) { e.preventDefault(); pick(0); chips[0].focus({ preventScroll: true }); }
    if (by) walk(by.dataset.walk); else if (at('#wk-all .key')) all.close();
    if (!live) return;
    if (record) live.invokeMethodAsync('OpenRecord', record.dataset.record, record.dataset.daily !== undefined);
    else if (at('[data-rotate]')) live.invokeMethodAsync('OpenRotate');
    else if (name && !e.defaultPrevented && !(e.ctrlKey || e.metaKey || e.shiftKey || e.altKey)) { e.preventDefault(); live.invokeMethodAsync('OpenChart', name.closest('[data-chart]').dataset.chart); }
  });
})();
