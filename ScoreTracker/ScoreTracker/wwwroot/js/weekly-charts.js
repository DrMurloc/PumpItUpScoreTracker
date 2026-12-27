(() => {
  const DECK = '[data-deck=week]', HIGH_ENOUGH = 28, ASIDE = 14, SAME_PRESS = 60;
  const all = document.getElementById('wk-all'), bar = document.querySelector('.wk-bar'), boards = document.querySelector(`.wk-boards > ${DECK}`);
  let live = null, open = boards?.dataset.open, written;
  window.weeklyCharts = { register(piece) { live = piece; document.documentElement.setAttribute('data-week-ready', ''); } };

  const addressOf = chart => { const at = new URL(location.href); at.searchParams.set('chart', chart); return at.href; };
  const write = () => {
    written = open; const address = addressOf(open), { piuDialog } = history.state ?? {};
    history.replaceState(piuDialog === undefined ? null : { ...history.state, piuDialog: address }, '', address);
  };
  if (open) write();
  document.addEventListener('chartopened', e => { if (!e.target.matches(DECK)) return; open = e.detail.open; if (!all.open) write(); });
  all?.addEventListener('close', () => { if (open !== written) write(); });
  addEventListener('popstate', e => {
    if (written === undefined || new URL(location.href).searchParams.get('chart') === written) return;
    e.stopImmediatePropagation(); history.replaceState(null, '', addressOf(written)); if (all.open) all.close(); else history.back();
  });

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
    if (by) walk(by.dataset.walk); else if (at('#wk-all .key')) all.close();
    if (!live) return;
    if (record) live.invokeMethodAsync('OpenRecord', record.dataset.record, false);
    else if (at('[data-rotate]')) live.invokeMethodAsync('OpenRotate');
    else if (name && !e.defaultPrevented && !(e.ctrlKey || e.metaKey || e.shiftKey || e.altKey)) { e.preventDefault(); live.invokeMethodAsync('OpenChart', name.closest('[data-chart]').dataset.chart); }
  });
})();
