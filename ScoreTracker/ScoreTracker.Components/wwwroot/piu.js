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
})();
