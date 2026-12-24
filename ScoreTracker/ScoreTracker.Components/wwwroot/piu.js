(() => {
  const can = 'commandForElement' in HTMLButtonElement.prototype;
  document.addEventListener('click', e => {
    const b = e.target.closest?.('[command]'); if (!b || b.disabled) return;
    const to = b.getAttribute('commandfor');
    if (to === null) { if (b.getAttribute('command') === 'close') b.closest('dialog')?.close(); return; }
    if (can) return;
    const d = document.getElementById(to); if (!d?.matches('dialog')) return;
    if (b.getAttribute('command') === 'close') d.close(); else if (!d.open) d.showModal();
  });

  let tip = null, wait = 0;
  const show = el => {
    const name = el.dataset.tip; if (!name) return;
    tip ??= Object.assign(document.createElement('div'), { className: 'piu-tip', popover: 'manual' }); tip.setAttribute('aria-hidden', 'true');
    document.body.append(tip); tip.textContent = name; try { tip.showPopover(); } catch { return; }
    const at = el.getBoundingClientRect(), w = tip.offsetWidth, h = tip.offsetHeight, above = at.top > h + 14;
    tip.style.left = `${Math.max(8, Math.min(at.left + at.width / 2 - w / 2, innerWidth - w - 8))}px`; tip.style.top = `${above ? at.top - h - 7 : at.bottom + 7}px`;
  };
  const hide = () => { clearTimeout(wait); if (tip?.matches(':popover-open')) tip.hidePopover(); };
  document.addEventListener('pointerover', e => { if (e.pointerType !== 'mouse') return; const el = e.target.closest?.('[data-tip]'); hide(); if (el) wait = setTimeout(() => el.isConnected && show(el), 350); });
  document.addEventListener('focusin', e => { const el = e.target.closest?.('[data-tip]'); if (el && e.target.matches(':focus-visible')) show(el); });
  for (const type of ['focusout', 'pointerdown', 'keydown']) document.addEventListener(type, hide, true);
  document.addEventListener('scroll', () => { const f = document.activeElement, at = f?.matches?.('[data-tip]:focus-visible') && f.getBoundingClientRect(); at && at.top >= 0 && at.bottom <= innerHeight ? show(f) : hide(); }, true);

  const arrivals = [];
  const arrives = (what, tell) => { arrivals.push([what, tell]); document.querySelectorAll(what).forEach(tell); };
  new MutationObserver(all => {
    for (const { addedNodes } of all) for (const n of addedNodes) if (n.nodeType === 1) for (const [what, tell] of arrivals) { if (n.matches(what)) tell(n); n.querySelectorAll(what).forEach(tell); }
  }).observe(document, { subtree: true, childList: true });

  let opener = null;
  document.addEventListener('click', e => { opener = e.target.closest?.('[popovertarget]') || opener; }, true);
  const openerOf = box => opener?.isConnected && opener.getAttribute('popovertarget') === box.id ? opener : document.querySelector(`[popovertarget="${box.id}"]`);
  const place = (box, by) => {
    const at = by.getBoundingClientRect(), gap = 6, edge = 10, w = box.offsetWidth, h = box.offsetHeight, want = box.dataset.place || 'bottom start';
    const up = want.includes('top') || (at.bottom + gap + h > innerHeight - edge && at.top - gap - h > edge);
    const from = want.includes('end') ? at.right - w : want.includes('center') ? at.left + at.width / 2 - w / 2 : at.left;
    const x = Math.max(edge, Math.min(from, document.documentElement.clientWidth - w - edge)), y = Math.max(edge, up ? at.top - gap - h : Math.min(at.bottom + gap, innerHeight - edge - h));
    box.style.left = `${x}px`; box.style.top = `${y}px`; box.style.setProperty('--from', `${at.left + at.width / 2 - x}px ${up ? '100%' : '0'}`);
  };
  document.addEventListener('beforetoggle', e => {
    const box = e.target; if (e.newState !== 'open' || !box.matches?.('.piu-float[popover]')) return;
    requestAnimationFrame(() => { const by = openerOf(box); if (by && box.matches(':popover-open')) place(box, by); });
  }, true);
  document.addEventListener('toggle', e => {
    const box = e.target, by = box.matches?.('.piu-float[popover]') && openerOf(box); if (!by) return;
    if (e.newState === 'open') place(box, by); by.setAttribute('aria-expanded', String(e.newState === 'open'));
  }, true);

  window.PIU = { arrives, openerOf, place };
})();
