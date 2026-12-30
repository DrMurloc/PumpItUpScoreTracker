(() => {
  const root = document.documentElement, phone = matchMedia('(max-width: 699.98px)');
  const DIALOG = 'dialog.piu-dialog', ASKS = `${DIALOG}[data-asks-first]`, LOCKED = '[data-only]', ONWARD = 'a[href]:not([target], [download], [href^="#"]), [data-leaves]', FIELD = ':is(input:not([type=hidden]), textarea, select)';
  const FLOAT = '.piu-float[popover]', SHEET = `${FLOAT}[data-sheet]`, ROW = ':scope > [role^=menuitem]';
  const all = (what, within = document) => [...within.querySelectorAll(what)], part = (box, name) => box.querySelector(`:scope > ${name}`);
  const openDialogs = () => all(`${DIALOG}:modal`), openDialog = () => openDialogs().at(-1), openFloats = () => all(`${FLOAT}:popover-open`);
  const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); };
  const lasts = () => parseFloat(getComputedStyle(root).getPropertyValue('--base')) * 1000;

  const first = new WeakMap(), wrote = new WeakSet(); let writing = null;
  const pickerOf = field => field.matches('[role=combobox]') ? field.closest('.piu-picker') : null;
  const valueOf = field => /^(checkbox|radio)$/.test(field.type) ? field.checked : pickerOf(field) ? `${pickerOf(field).dataset.pick} ${field.value}` : field.value;
  const fieldsOf = d => all(FIELD, d).filter(field => field.closest(DIALOG) === d && !field.closest('[data-only-looks]')), isSaving = field => !!field.closest('form[aria-busy=true]'), writesIn = d => writing?.closest(DIALOG) === d;
  const rememberField = field => first.set(field, valueOf(field)), remember = d => fieldsOf(d).forEach(field => { if (!wrote.has(d) || !first.has(field)) rememberField(field); });
  const isChanged = field => first.has(field) && first.get(field) !== valueOf(field), changed = d => fieldsOf(d).filter(isChanged);
  const lost = (d, within) => d.matches(ASKS) && wrote.has(d) ? changed(d).filter(field => !isSaving(field) && (!within || field.closest(within))) : [], unsaved = d => lost(d).length > 0;
  const onward = new WeakMap(), stays = d => { onward.get(d)?.tell(true); onward.delete(d); };
  const ask = (d, wish) => { stays(d); if (wish) onward.set(d, wish); d.dataset.asking = ''; d.querySelector('[data-keep]').focus(); };
  const asksForNothing = d => { const wish = onward.get(d); return !lost(d).some(field => !wish || wish.fields.includes(field)); };
  const askNoMore = d => { stays(d); d.removeAttribute('data-asking'); d.querySelector('.head .piu-h2').focus({ preventScroll: true }); };
  const goOn = d => {
    stays(d); d.removeAttribute('data-asking'); const left = lost(d), field = left.length > 0 && !left.includes(writing) ? left[0] : writesIn(d) ? writing : fieldsOf(d)[0];
    const part = field.closest('[role=tabpanel][hidden]'); if (part) document.getElementById(part.getAttribute('aria-labelledby')).click(); field.focus();
  };
  const leaves = (d, within) => new Promise(tell => { const fields = lost(d, within); if (fields.length > 0) ask(d, { fields, tell }); else tell(false); });
  const leave = d => { if (d.matches(LOCKED)) return; if (unsaved(d)) ask(d); else d.close(); };
  const putOneBack = field => {
    const was = first.get(field); if (pickerOf(field)) { PIU.putThePickBack(field, was); return; } if (typeof was === 'boolean') field.checked = was; else field.value = was;
    if (field.type !== 'radio' || was) for (const type of ['input', 'change']) field.dispatchEvent(new Event(type, { bubbles: true }));
  };
  const putBack = fields => {
    const wasOff = field => first.get(field) === false, those = fields.filter(isChanged);
    for (const field of [...those.filter(each => !wasOff(each)), ...those.filter(each => wasOff(each))]) putOneBack(field);
    for (const field of fields.filter(isChanged)) putOneBack(field);
  };
  const discard = d => {
    const wish = onward.get(d); if (!wish) { putBack(fieldsOf(d)); d.close(); return; }
    onward.delete(d); d.removeAttribute('data-asking'); putBack(wish.fields); wish.tell(false);
  };
  for (const type of ['pointerdown', 'focusin']) document.addEventListener(type, e => {
    const d = e.target.closest?.(DIALOG); if (!d) return;
    if (e.target.matches(FIELD)) writing = e.target; if (d.matches(ASKS)) remember(d);
  }, true);
  const note = el => { const d = el?.closest(DIALOG); if (d) wrote.add(d); };
  document.addEventListener('input', e => note(e.target), true);
  document.addEventListener('click', e => note(e.target.closest?.('.piu-picker [role=option]')), true);

  const came = new WeakMap(), granted = new WeakMap(), inTheWayOf = d => openDialogs().find(each => !each.contains(d));
  const show = d => { const menu = d.closest('.piu-menu'); if (menu && !menu.matches(':popover-open')) menu.showPopover(); d.showModal(); };
  const swap = (from, to, way) => {
    for (const d of [from, to]) d.dataset.way = way;
    from.close(); show(to);
    setTimeout(() => { for (const d of [from, to]) d.removeAttribute('data-way'); }, lasts() + 40);
  };
  const lead = (from, to, by) => { came.set(to, { from, by, at: part(from, '.body').scrollTop }); swap(from, to, 'in'); };
  const back = d => {
    const { from, by, at } = came.get(d) ?? {}; if (!from?.isConnected) return;
    swap(d, from, 'back'); part(from, '.body').scrollTop = at; by?.focus({ preventScroll: true });
  };
  const press = (by, e) => {
    const to = document.getElementById(by.getAttribute('commandfor')); if (!to?.matches(DIALOG) || to.open) return;
    const from = inTheWayOf(to), float = by.closest(FLOAT), near = float && !float.contains(to) ? PIU.openerOf(float) : by; near?.focus({ preventScroll: true });
    to.toggleAttribute('data-led', !!from); if (!from) { came.delete(to); return; }
    e.preventDefault(); lead(from, to, near);
  };
  const grant = d => {
    const wish = d.dataset.wish, open = wish.startsWith('open'); if (granted.get(d) === wish) return;
    granted.set(d, wish); if (open === d.open) return; if (!open) { d.close(); return; }
    const from = inTheWayOf(d); d.dataset.led = ''; if (from) lead(from, d, document.activeElement); else { came.delete(d); show(d); }
  };

  const opened = d => {
    if (!d.checkVisibility()) { d.close(); return; }
    PIU.tell(d, d.id, true); pullable(d); keys(); if (d.dataset.way === 'back') return;
    wrote.delete(d); if (d.matches(ASKS)) remember(d);
    const field = fieldsOf(d).find(each => each.closest('[data-focus]')), at = document.activeElement;
    if (field) field.focus(); else if (!d.contains(at) || at === d || at.closest('.head') || d.matches(LOCKED)) d.querySelector('.head .piu-h2').focus({ preventScroll: true });
  };
  const closed = d => {
    PIU.tell(d, d.id, false); stays(d); d.removeAttribute('data-asking'); d.removeAttribute('data-keys');
    all(`${DIALOG}:modal`, d).forEach(inner => inner.close()); const menu = d.closest('.piu-menu'); if (menu?.matches(':popover-open')) menu.hidePopover();
  };
  const turned = new Set(), up = new WeakMap(), named = d => `${location.pathname} ${d.id}`; let soon = 0;
  const turn = d => { if (d.open && up.has(d)) return; if (d.open) { up.set(d, named(d)); opened(d); } else { up.delete(d); closed(d); } };
  const settle = () => { turned.forEach(turn); turned.clear(); step(); if (!openDialog()) PIU.forget(); };
  const stay = d => { d.setAttribute('open', ''); if (up.get(d) !== named(d)) d.close(); };
  new MutationObserver(seen => {
    const wishes = seen.filter(x => x.attributeName === 'data-wish').map(x => x.target);
    wishes.sort((a, b) => b.dataset.wish.localeCompare(a.dataset.wish)).forEach(grant);
    seen.forEach(({ attributeName, target }) => { if (attributeName !== 'open' || !target.matches(DIALOG)) return; if (!target.open && target.matches(':modal')) stay(target); else turned.add(target); });
    all(`${ASKS}[data-asking]:modal`).filter(asksForNothing).forEach(askNoMore);
    if (turned.size || stepped && !openDialog()) { clearTimeout(soon); soon = setTimeout(settle); }
  }).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['open', 'data-wish', 'aria-busy'] });
  addEventListener('click', () => { if (turned.size) { clearTimeout(soon); settle(); } }, true);

  let over = []; const lying = () => { over = over.filter(({ box }) => box.isConnected); return over; }, topmost = () => { const lies = lying().at(-1), d = openDialog(); return lies && (!d || d.contains(lies.box)) ? lies : null; };
  const lies = (box, leaves) => { over.push({ box, leaves }); step(); }, liesNoMore = box => { over = over.filter(each => each.box !== box); step(); };
  const beneath = () => history.state?.piuDialog ?? ''; let stepped = false, here = location.href, own = beneath(), turnsPage = null;
  const look = () => { here = location.href; own = beneath(); };
  for (const name of ['pushState', 'replaceState']) { const go = history[name]; history[name] = (...given) => { go.apply(history, given); look(); }; }
  const step = () => {
    const on = !!openDialog() || lying().length > 0 || PIU.holdsBack(); if (on === stepped) return; stepped = on;
    if (on && !own) { history.scrollRestoration = 'manual'; try { history.pushState({ ...history.state, piuDialog: here }, ''); } catch { } history.scrollRestoration = 'auto'; }
    else if (!on && own && own !== here) history.replaceState(history.state, '', own);
  };
  addEventListener('popstate', e => {
    const from = here, was = own; look(); if (was === here || own && own === from || turnsPage?.()) e.stopImmediatePropagation();
    if (own) return; setTimeout(() => { if (!beneath()) history.scrollRestoration = 'auto'; });
    const d = openDialog(), on = topmost(), had = stepped; stepped = false; if (had && on) { stepped = true; on.leaves(); if (stepped) history.forward(); return; } if (!d && was === here && PIU.holdsBack()) { PIU.askOnBack(() => history.back()); return; }
    if (!had || !d) { if (was === here) history.back(); return; }
    leave(d); if (lying().length) { stepped = true; history.forward(); } else if (d.open) step();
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
    only = !!sheet && !sheet.contains(at); began = at.matches(DIALOG) && !openFloats().some(box => !box.contains(at)) && beside(at, e) ? at : null; take(e);
  }, true);
  document.addEventListener('pointermove', e => { if (!pull) return; pull.by = Math.max(0, e.clientY - pull.from); pull.box.style.translate = `0 ${pull.by}px`; });
  document.addEventListener('pointerup', () => letGo(90));
  document.addEventListener('pointercancel', () => { only = false; letGo(Infinity); });

  document.addEventListener('click', e => {
    const at = e.target; if (!at.closest) return; const d = at.closest(DIALOG);
    if (only && e.detail || at.closest('.piu-menu > [aria-disabled=true]:not([data-waits])')) { only = false; stop(e); return; }
    if (d && at.closest('[command=close]') && unsaved(d)) { ask(d); stop(e); return; }
    const on = d && PIU.isPlain(e) ? at.closest(ONWARD) : null;
    if (on && lost(d, on.dataset.leaves).length > 0) { stop(e); leaves(d, on.dataset.leaves).then(isStaying => { if (isStaying) return; on.focus({ preventScroll: true }); on.click(); }); return; }
    if (at === began && beside(at, e)) leave(at);
    if (d?.matches('[data-asking]')) { if (at.closest('[data-discard]')) discard(d); else if (at.closest('[data-keep], .body')) goOn(d); }
    if (at.closest('[data-shut]')) at.closest(FLOAT)?.hidePopover();
    if (at.closest(`${DIALOG} > .head > [data-back]`)) back(d);
    const by = at.closest('[command=show-modal]'); if (by) press(by, e);
  }, true);
  let isForAList = false;
  document.addEventListener('cancel', e => {
    const d = e.target; if (!d.matches(DIALOG)) return;
    if (d.matches(LOCKED) || isForAList) e.preventDefault(); else if (unsaved(d)) { e.preventDefault(); ask(d); }
    isForAList = false;
  }, true);
  document.addEventListener('keydown', e => {
    isForAList = e.key === 'Escape' && !!e.target.closest?.('option'); const d = e.key === 'Escape' && !e.isComposing && !isForAList ? openDialog() : null; if (!d) return;
    const floats = openFloats(), over = floats.filter(box => !box.contains(d)).at(-1), asking = d.matches('[data-asking]');
    if (floats.length || asking || d.matches(LOCKED) || unsaved(d)) e.preventDefault(); else return;
    if (over) over.hidePopover(); else if (asking) goOn(d); else leave(d);
  }, true);

  const rowsOf = menu => all(`${ROW}:not(:disabled)`, menu);
  const enter = menu => { if (!menu.contains(document.activeElement)) (part(menu, '[aria-checked=true]') ?? rowsOf(menu)[0])?.focus({ preventScroll: true }); };
  document.addEventListener('click', e => {
    const row = e.target.closest?.('.piu-menu > [role^=menuitem]'), menu = row?.parentElement; if (!menu?.matches(':popover-open')) return;
    if (!menu.contains(document.getElementById(row.getAttribute('commandfor')))) menu.hidePopover();
  });
  document.addEventListener('keydown', e => {
    const by = e.key === 'ArrowDown' ? e.target.closest?.('[popovertarget]') : null, its = by && document.getElementById(by.getAttribute('popovertarget'));
    if (its?.matches('.piu-menu:not(:popover-open)')) { e.preventDefault(); by.click(); enter(its); return; }
    const menu = e.target.closest?.('.piu-menu:popover-open'); if (!menu || e.target.closest(DIALOG) !== menu.closest(DIALOG)) return; if (e.key === 'Tab') { menu.hidePopover(); return; }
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
    for (const box of openFloats()) if (box.popover !== 'manual' && !box.contains(e.target) && !e.target.contains(box) && !PIU.openerOf(box)?.contains(e.target)) box.hidePopover();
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

  Object.assign(PIU, { step, lies, liesNoMore, rememberField, putBack, stays: (el, within) => leaves(el.closest(DIALOG), within), onBack: turns => { turnsPage = turns; } }); step();
  PIU.arrives(`${DIALOG}[data-wish]`, grant);
  PIU.arrives(`${DIALOG}[open]`, d => { if (d.matches(':modal')) return; d.removeAttribute('open'); d.showModal(); if (writesIn(d)) writing.focus(); });
})();
