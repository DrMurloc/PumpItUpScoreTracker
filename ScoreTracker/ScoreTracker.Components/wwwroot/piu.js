(() => {
  Element.prototype.checkVisibility ??= function (o) { return this.getClientRects().length > 0 && (!o?.visibilityProperty || getComputedStyle(this).visibility !== 'hidden'); };

  const can = 'commandForElement' in HTMLButtonElement.prototype;
  document.addEventListener('click', e => {
    const b = e.target.closest?.('[command]'); if (!b || b.disabled) return;
    const to = b.getAttribute('commandfor');
    if (to === null) { if (b.getAttribute('command') === 'close') b.closest('dialog')?.close(); return; }
    if (can) return;
    const d = document.getElementById(to); if (!d?.matches('dialog')) return;
    if (b.getAttribute('command') === 'close') d.close(); else if (!d.open) d.showModal();
  });

  let tip = null, wait = 0, under = null;
  const show = el => {
    const name = el.dataset.tip; if (!name) return;
    tip ??= Object.assign(document.createElement('div'), { className: 'piu-tip', popover: 'manual' }); tip.setAttribute('aria-hidden', 'true');
    if (tip.textContent !== name) tip.textContent = name;
    if (!isOpen()) { document.body.append(tip); try { tip.showPopover(); } catch { return; } }
    const at = el.getBoundingClientRect(), w = tip.offsetWidth, h = tip.offsetHeight, above = at.top > h + 14;
    tip.style.left = `${Math.max(8, Math.min(at.left + at.width / 2 - w / 2, innerWidth - w - 8))}px`; tip.style.top = `${above ? at.top - h - 7 : at.bottom + 7}px`;
  };
  const isOpen = () => tip?.matches(':popover-open'), hide = () => { clearTimeout(wait); under = null; if (isOpen()) tip.hidePopover(); };
  document.addEventListener('pointerover', e => {
    if (e.pointerType !== 'mouse') return; const el = e.target.closest?.('[data-tip]'); hide(); if (!el) return;
    under = { el, x: e.clientX, y: e.clientY }; wait = setTimeout(() => el.isConnected && show(el), 350);
  });
  document.addEventListener('pointermove', ({ clientX: x, clientY: y }) => { if (under) Object.assign(under, { x, y }); });
  const isStillUnder = () => under && document.elementFromPoint(under.x, under.y)?.closest('[data-tip]') === under.el;
  document.addEventListener('focusin', e => { const el = e.target.closest?.('[data-tip]'); if (el && e.target.matches(':focus-visible')) show(el); });
  for (const type of ['focusout', 'pointerdown', 'keydown']) document.addEventListener(type, hide, true);
  document.addEventListener('scroll', () => {
    if (isStillUnder()) { if (isOpen()) show(under.el); return; }
    const f = document.activeElement, at = f?.matches?.('[data-tip]:focus-visible') && f.getBoundingClientRect(); at && at.top >= 0 && at.bottom <= innerHeight ? show(f) : hide();
  }, true);

  const arrivals = [];
  const arrives = (what, tell) => { arrivals.push([what, tell]); document.querySelectorAll(what).forEach(tell); };
  new MutationObserver(all => {
    const added = new Set(); for (const { addedNodes } of all) for (const n of addedNodes) if (n.nodeType === 1) added.add(n);
    for (const n of added) if (!added.has(n.parentNode)) for (const [what, tell] of arrivals) { if (n.matches(what)) tell(n); n.querySelectorAll(what).forEach(tell); }
  }).observe(document, { subtree: true, childList: true });

  const OPENS = ':not([popovertargetaction=hide])'; let opener = null, awaited = null;
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`[popovertarget]${OPENS}`), box = by?.getAttribute('popovertarget'); awaited = by && !document.getElementById(box) ? box : null;
    if (by) { opener = by; by.focus({ preventScroll: true }); }
  }, true);
  arrives('.piu-float[popover]', box => { if (box.id !== awaited) return; awaited = null; box.showPopover(opener?.isConnected ? { source: opener } : undefined); });

  const openerOf = box => opener?.isConnected && opener.getAttribute('popovertarget') === box.id ? opener : document.querySelector(`[popovertarget="${box.id}"]${OPENS}`);
  const spotOf = by => {
    const { left, right, width, top, bottom } = by.getBoundingClientRect(), tile = by.matches('.piu-info') && by.closest('.piu-hero, .piu-stat'); if (!tile) return { left, right, width, top, bottom };
    const number = tile.querySelector('.n'), low = number ? number.getBoundingClientRect().bottom + parseFloat(getComputedStyle(number).fontSize) * .14 : 0;
    return { left, right, width, top, bottom: Math.max(tile.getBoundingClientRect().bottom, low) };
  };
  const place = (box, by) => {
    if (box.dataset.sheet !== undefined) return;
    box.style.left = box.style.top = '0';
    const at = spotOf(by), gap = 6, edge = 10, w = box.offsetWidth, h = box.offsetHeight, want = box.dataset.place || 'bottom start';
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

  const EVENTS = ['openchanged', 'folderpicked', 'writing', 'tickasked', 'picked', 'filegiven', 'savestopped', 'savetouched', 'chartopened', 'switched', 'lightpicked', 'levelspicked', 'oddspicked', 'filterasked', 'mixeslooked'], said = new Map();
  document.addEventListener('DOMContentLoaded', () => EVENTS.forEach(name => window.Blazor?.registerCustomEventType(name, { createEventArgs: e => e.detail })));
  const say = ({ to, id, open }) => to.dispatchEvent(new CustomEvent('openchanged', { bubbles: true, detail: { id, open } }));
  const tell = (to, id, open) => { const last = { to, id, open }; said.set(`${to.id}/${id}`, last); say(last); };
  document.addEventListener('components-reconnect-state-changed', e => { if (e.detail.state === 'hide') said.forEach(last => { if (last.to.isConnected) say(last); }); }, true);
  const afterADrop = tell => document.addEventListener('components-reconnect-state-changed', e => { if (!['show', 'retrying'].includes(e.detail.state)) tell(); }, true);

  const asked = new Set(), slotOf = name => document.querySelector(`[data-slot="${CSS.escape(name)}"]`);
  const ask = (name, open) => { if (open) asked.add(name); else asked.delete(name); const host = document.querySelector('.piu-ondemand'); if (host) tell(host, name, open); };
  const forget = () => asked.forEach(name => { const d = slotOf(name)?.closest('dialog'); if (d && !d.open) ask(name, false); });
  arrives('.piu-ondemand', host => asked.forEach(name => tell(host, name, true)));
  arrives('.piu-ondemand > [data-for]', piece => {
    const slot = slotOf(piece.dataset.for); if (!slot) return;
    slot.querySelectorAll(':scope > :not([data-for])').forEach(x => { x.dataset.standsIn = ''; }); slot.append(piece);
  });
  arrives('button[data-asks]:not([command])', by => by.setAttribute('aria-expanded', 'false'));
  document.addEventListener('click', e => {
    const by = e.target.closest?.('button[data-asks]'), slot = by && slotOf(by.dataset.asks); if (!slot) return;
    const row = !by.matches('[command]'), open = !row || by.getAttribute('aria-expanded') === 'false';
    if (row) { by.setAttribute('aria-expanded', String(open)); slot.hidden = !open; }
    ask(by.dataset.asks, open);
  });

  const isPlain = e => e.button === 0 && !e.ctrlKey && !e.metaKey && !e.shiftKey && !e.altKey;
  const A_FRAME = 300, NO_FRAMES = 60; let followed = null, isLeaving = false;
  const follow = link => {
    let isOver = false; const go = () => { if (isOver) return; isOver = true; followed = link; link.click(); followed = null; isLeaving = true; };
    requestAnimationFrame(() => setTimeout(go)); setTimeout(go, isLeaving ? NO_FRAMES : A_FRAME);
  };
  const isFollowed = link => link === followed, isOnItsWay = () => isLeaving;
  addEventListener('pageshow', () => { isLeaving = false; });

  window.PIU = { arrives, openerOf, spotOf, place, tell, forget, afterADrop, isPlain, follow, isFollowed, isOnItsWay };
})();
