(() => {
  const root = document.documentElement, phone = matchMedia('(max-width: 699.98px)');
  const DIALOG = 'dialog.piu-dialog', ASKS = `${DIALOG}[data-asks-first]`, LOCKED = '[data-only]', FIELD = ':is(input:not([type=hidden]), textarea, select)';
  const FLOAT = '.piu-float[popover]', SHEET = `${FLOAT}[data-sheet]`, ROW = ':scope > [role^=menuitem]';
  const all = (what, within = document) => [...within.querySelectorAll(what)], part = (box, name) => box.querySelector(`:scope > ${name}`);
  const openDialog = () => document.querySelector(`${DIALOG}:modal`), openFloats = () => all(`${FLOAT}:popover-open`);
  const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); };
  const lasts = () => parseFloat(getComputedStyle(root).getPropertyValue('--base')) * 1000;

  const first = new WeakMap(), wrote = new WeakSet(); let writing = null;
  const valueOf = field => /^(checkbox|radio)$/.test(field.type) ? field.checked : field.value;
  const remember = d => all(FIELD, d).forEach(field => { if (!wrote.has(d) || !first.has(field)) first.set(field, valueOf(field)); });
  const changed = d => all(FIELD, d).filter(field => first.has(field) && first.get(field) !== valueOf(field));
  const unsaved = d => d.matches(ASKS) && wrote.has(d) && changed(d).length > 0;
  const ask = d => { d.dataset.asking = ''; d.querySelector('[data-keep]').focus(); };
  const goOn = d => { d.removeAttribute('data-asking'); (d.contains(writing) ? writing : d.querySelector(FIELD)).focus(); };
  const leave = d => { if (unsaved(d)) ask(d); else d.close(); };
  const discard = d => {
    for (const field of changed(d)) {
      const was = first.get(field); if (typeof was === 'boolean') field.checked = was; else field.value = was;
      if (field.type !== 'radio' || was) for (const type of ['input', 'change']) field.dispatchEvent(new Event(type, { bubbles: true }));
    }
    d.close();
  };
  for (const type of ['pointerdown', 'focusin']) document.addEventListener(type, e => {
    const d = e.target.closest?.(ASKS); if (!d) return;
    remember(d); if (e.target.matches(FIELD)) writing = e.target;
  }, true);
  document.addEventListener('input', e => { const d = e.target.closest?.(ASKS); if (d) wrote.add(d); }, true);

  const came = new WeakMap();
  const swap = (from, to, way) => {
    for (const d of [from, to]) d.dataset.way = way;
    from.close(); to.showModal();
    setTimeout(() => { for (const d of [from, to]) d.removeAttribute('data-way'); }, lasts() + 40);
  };
  const lead = (from, to, by) => { came.set(to, { from, by, at: part(from, '.body').scrollTop }); swap(from, to, 'in'); };
  const back = d => {
    const { from, by, at } = came.get(d) ?? {}; if (!from?.isConnected) return;
    swap(d, from, 'back'); part(from, '.body').scrollTop = at; by?.focus({ preventScroll: true });
  };
  const press = (by, e) => {
    const to = document.getElementById(by.getAttribute('commandfor')), from = openDialog(); if (!to?.matches(DIALOG) || to === from) return;
    const float = by.closest(FLOAT), near = float ? PIU.openerOf(float) : by; near?.focus({ preventScroll: true });
    to.toggleAttribute('data-led', !!from); if (!from) { came.delete(to); return; }
    e.preventDefault(); lead(from, to, near);
  };
  const grant = d => {
    const open = d.dataset.wish.startsWith('open'), from = openDialog(); if (open === d.open) return;
    if (!open) { d.close(); return; }
    d.dataset.led = ''; if (from) lead(from, d, document.activeElement); else { came.delete(d); d.showModal(); }
  };

  const opened = d => {
    PIU.tell(d, d.id, true); pullable(d); keys(); if (d.dataset.way === 'back') return;
    wrote.delete(d); if (d.matches(ASKS)) remember(d);
    const field = d.querySelector(`${FIELD}:is([data-focus], [data-focus] *)`), at = document.activeElement;
    if (field) field.focus(); else if (!d.contains(at) || at === d || at.closest('.head') || d.matches(LOCKED)) d.querySelector('.head .piu-h2').focus({ preventScroll: true });
  };
  const closed = d => { PIU.tell(d, d.id, false); d.removeAttribute('data-asking'); d.removeAttribute('data-keys'); };
  const turned = new Set(); let soon = 0;
  const settle = () => { turned.forEach(d => (d.open ? opened : closed)(d)); turned.clear(); step(); if (!openDialog()) PIU.forget(); };
  new MutationObserver(seen => {
    const wishes = seen.filter(x => x.attributeName === 'data-wish').map(x => x.target);
    wishes.sort((a, b) => b.dataset.wish.localeCompare(a.dataset.wish)).forEach(grant);
    seen.forEach(x => { if (x.attributeName === 'open' && x.target.matches(DIALOG)) turned.add(x.target); });
    if (turned.size || stepped && !openDialog()) { clearTimeout(soon); soon = setTimeout(settle); }
  }).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['open', 'data-wish'] });

  const beneath = () => history.state?.piuDialog ?? ''; let stepped = false, here = location.href, own = beneath();
  const look = () => { here = location.href; own = beneath(); };
  for (const name of ['pushState', 'replaceState']) { const go = history[name]; history[name] = (...given) => { go.apply(history, given); look(); }; }
  const step = () => {
    const on = !!document.querySelector(`${DIALOG}:modal:not(${LOCKED})`); if (on === stepped) return; stepped = on;
    try { if (on && !own) history.pushState({ ...history.state, piuDialog: here }, ''); else if (!on && own) history.back(); } catch { }
  };
  addEventListener('popstate', e => {
    const from = here, was = own; look(); if (was === here || own && own === from) e.stopImmediatePropagation();
    if (!stepped || own) return;
    stepped = false; const d = openDialog(); if (!d) return; leave(d); if (d.open) step();
  });

  const beside = (d, e) => { const at = d.getBoundingClientRect(); return e.clientX < at.left || e.clientX > at.right || e.clientY < at.top || e.clientY > at.bottom; };
  let pull = null, began = null, only = false; const held = new WeakSet();
  const pullable = box => { if (held.has(box)) return; held.add(box); box.addEventListener('touchmove', e => { if (pull) e.preventDefault(); }, { passive: false }); };
  const take = e => {
    const box = e.target.closest(`${DIALOG}:modal, ${SHEET}`); if (!box || e.target.closest('button, a, input, select, textarea') || box.matches(DIALOG) && !part(box, '.grab').checkVisibility()) return;
    const at = box.getBoundingClientRect(), head = part(box, '.head'); if (e.clientY < at.top || e.clientY > (head ? head.getBoundingClientRect().bottom : at.top + 56)) return;
    pull = { box, from: e.clientY, by: 0 }; e.target.setPointerCapture(e.pointerId); box.style.transition = 'none';
  };
  const letGo = far => {
    if (!pull) return; const { box, by } = pull, dialog = box.matches(DIALOG), gone = by > far; pull = null; box.style.transition = '';
    if (gone && dialog) leave(box); else if (gone) box.hidePopover();
    setTimeout(() => { box.style.translate = ''; }, gone && !dialog ? lasts() : 0);
  };
  document.addEventListener('pointerdown', e => {
    const at = e.target, sheet = document.querySelector(`${SHEET}:popover-open`); if (!at.closest) return;
    only = !!sheet && !sheet.contains(at); began = at.matches(`${DIALOG}:not(${LOCKED})`) && !openFloats().length && beside(at, e) ? at : null; take(e);
  }, true);
  document.addEventListener('pointermove', e => { if (!pull) return; pull.by = Math.max(0, e.clientY - pull.from); pull.box.style.translate = `0 ${pull.by}px`; });
  document.addEventListener('pointerup', () => letGo(90));
  document.addEventListener('pointercancel', () => { only = false; letGo(Infinity); });

  document.addEventListener('click', e => {
    const at = e.target; if (!at.closest) return; const d = at.closest(DIALOG);
    if (only && e.detail || at.closest('.piu-menu > [aria-disabled=true]')) { only = false; stop(e); return; }
    if (d && at.closest('[command=close]') && unsaved(d)) { ask(d); stop(e); return; }
    if (at === began && beside(at, e)) leave(at);
    if (d?.matches('[data-asking]')) { if (at.closest('[data-discard]')) discard(d); else if (at.closest('[data-keep], .body')) goOn(d); }
    if (at.closest('[data-shut]')) at.closest(FLOAT)?.hidePopover();
    if (at.closest(`${DIALOG} > .head > [data-back]`)) back(d);
    const by = at.closest('[command=show-modal]'); if (by) press(by, e);
  }, true);
  document.addEventListener('cancel', e => {
    const d = e.target; if (!d.matches(DIALOG)) return;
    if (d.matches(LOCKED)) e.preventDefault(); else if (unsaved(d)) { e.preventDefault(); ask(d); }
  }, true);
  document.addEventListener('keydown', e => {
    const d = e.key === 'Escape' && !e.isComposing ? openDialog() : null, float = openFloats().at(-1), asking = d?.matches('[data-asking]'); if (!d) return;
    if (float || asking || d.matches(LOCKED) || unsaved(d)) e.preventDefault(); else return;
    if (float) float.hidePopover(); else if (asking) goOn(d); else if (!d.matches(LOCKED)) ask(d);
  }, true);

  const rowsOf = menu => all(`${ROW}:not(:disabled)`, menu);
  const enter = menu => { if (!menu.contains(document.activeElement)) (part(menu, '[aria-checked=true]') ?? rowsOf(menu)[0])?.focus({ preventScroll: true }); };
  document.addEventListener('click', e => { const menu = e.target.closest?.('.piu-menu > [role^=menuitem]')?.parentElement; if (menu?.matches(':popover-open')) menu.hidePopover(); });
  document.addEventListener('keydown', e => {
    const by = e.key === 'ArrowDown' ? e.target.closest?.('[popovertarget]') : null, its = by && document.getElementById(by.getAttribute('popovertarget'));
    if (its?.matches('.piu-menu:not(:popover-open)')) { e.preventDefault(); by.click(); enter(its); return; }
    const menu = e.target.closest?.('.piu-menu:popover-open'); if (!menu) return; if (e.key === 'Tab') { menu.hidePopover(); return; }
    const rows = rowsOf(menu), at = rows.indexOf(e.target.closest('[role^=menuitem]')), last = rows.length - 1;
    const letter = e.key.length === 1 && e.key !== ' ' && !e.ctrlKey && !e.metaKey && !e.altKey ? e.key.toLowerCase() : null;
    const to = letter ? [...rows.slice(at + 1), ...rows.slice(0, at + 1)].find(row => row.textContent.trim().toLowerCase().startsWith(letter))
      : rows[{ ArrowDown: at === last ? 0 : at + 1, ArrowUp: at < 1 ? last : at - 1, Home: 0, End: last }[e.key]];
    if (to) { e.preventDefault(); to.focus(); }
  });

  const sheet = box => {
    const tall = box.matches('.piu-menu') ? all(ROW, box).length > 7 : box.dataset.wide !== undefined || box.scrollHeight > innerHeight * .45;
    box.toggleAttribute('data-sheet', phone.matches && tall); if (box.dataset.sheet === undefined) return;
    pullable(box); for (const name of ['left', 'top', '--from']) box.style.removeProperty(name);
  };
  const asDialog = (box, on) => {
    if (on) { box.dataset.role = box.getAttribute('role'); box.setAttribute('role', 'dialog'); box.setAttribute('aria-modal', 'true'); }
    else if (box.dataset.role) { box.setAttribute('role', box.dataset.role); box.removeAttribute('data-role'); box.removeAttribute('aria-modal'); }
  };
  const put = box => { const by = PIU.openerOf(box); if (by && box.matches(':popover-open')) PIU.place(box, by); };
  const grown = new ResizeObserver(seen => requestAnimationFrame(() => seen.forEach(x => put(x.target))));
  document.addEventListener('beforetoggle', e => {
    const box = e.target; if (e.newState !== 'open' || !box.matches?.(FLOAT)) return;
    box.removeAttribute('data-sheet'); if (box.matches('.piu-menu, [data-wide]')) sheet(box);
    requestAnimationFrame(() => { if (box.matches(':popover-open')) sheet(box); });
  }, true);
  document.addEventListener('toggle', e => {
    const box = e.target, open = e.newState === 'open'; if (!box.matches?.(FLOAT)) return;
    if (open) { sheet(box); grown.observe(box); } else grown.unobserve(box);
    if (box.matches('.piu-menu')) { if (open) enter(box); } else asDialog(box, open && box.dataset.sheet !== undefined);
    if (box.matches('.piu-pop')) PIU.tell(box, box.id, open);
  }, true);

  document.addEventListener('focusin', e => {
    for (const box of openFloats()) if (box.popover !== 'manual' && !box.contains(e.target) && !PIU.openerOf(box)?.contains(e.target)) box.hidePopover();
    const body = e.target.closest(DIALOG)?.querySelector(':scope > .body'); if (!body) return;
    if (body.scrollHeight > body.clientHeight + 1 && !body.querySelector('a[href], button, input, select, textarea, summary, [tabindex]')) body.tabIndex = 0; else body.removeAttribute('tabindex');
  });

  let due = 0;
  const follow = e => {
    const pane = e.target instanceof Element ? e.target : null; if (due || pane?.closest('.piu-float')) return;
    due = requestAnimationFrame(() => {
      due = 0;
      for (const box of openFloats()) {
        const by = PIU.openerOf(box); if (!by || box.dataset.sheet !== undefined) continue;
        const at = by.getBoundingClientRect(), seen = pane?.contains(by) ? pane.getBoundingClientRect() : { top: 0, bottom: innerHeight };
        if (at.bottom < Math.max(0, seen.top) || at.top > Math.min(innerHeight, seen.bottom)) box.hidePopover(); else PIU.place(box, by);
      }
    });
  };
  document.addEventListener('scroll', follow, { capture: true, passive: true }); addEventListener('resize', follow);

  const view = window.visualViewport;
  const keys = () => {
    const d = openDialog(); if (!d || !view) return;
    const room = Math.round(innerHeight - view.height - view.offsetTop), up = phone.matches && room > 80 && view.scale < 1.05;
    d.toggleAttribute('data-keys', up); d.style.setProperty('--keys', up ? `${room}px` : '0px');
  };
  view?.addEventListener('resize', keys); view?.addEventListener('scroll', keys);
  new ResizeObserver(() => { if (!openDialog()) root.toggleAttribute('data-bar', innerWidth > root.clientWidth); }).observe(root);

  PIU.arrives(`${DIALOG}[data-wish]`, grant);
})();
