(() => {
  const TICK = 'input:is([type=radio], [type=checkbox])', LIST = 'select.piu-select', SLIDE = '.piu-range input[type=range]', PICK = `:is(${TICK}, ${LIST}, ${SLIDE})`, SET = '[data-picks]:not([role=tablist])', SOON = 300, all = (what, within = document) => [...within.querySelectorAll(what)];
  const states = new WeakMap(), setOf = el => el.closest?.(SET), boxesOf = set => all(PICK, set).filter(box => setOf(box) === set);
  const stateOf = set => states.get(set) ?? states.set(set, { told: +set.dataset.picks, mine: new Map() }).get(set);
  const shown = list => { list.parentElement.querySelectorAll(':scope > .pics > [data-of]').forEach(picture => { picture.hidden = picture.dataset.of !== list.value; }); if (list.hidden) PIU.paintMix(list); PIU.paintOrder?.(list); };
  const now = box => box.matches(TICK) ? box.checked : box.value, holds = box => box.matches(LIST) ? [...box.options].find(row => row.dataset.on !== undefined)?.value ?? '' : box.matches(SLIDE) ? box.dataset.on : box.dataset.on !== undefined;
  const put = (box, to) => { const isNew = now(box) !== to; if (isNew) { if (box.matches(TICK)) box.checked = to; else box.value = to; } if (box.matches(LIST)) shown(box); return isNew; };
  const note = set => { const state = stateOf(set); state.told++; state.mine = new Map(boxesOf(set).map(box => [box, now(box)])); };
  const settle = set => {
    if (set.querySelector(':scope > .track[data-held]')) return;
    const state = stateOf(set), heard = +set.dataset.picks; state.told = Math.max(state.told, heard);
    let wentBack = false;
    for (const box of boxesOf(set)) {
      const isMine = heard < state.told && state.mine.has(box); wentBack = put(box, isMine ? state.mine.get(box) : holds(box)) || wentBack; if (box.matches(TICK)) box.indeterminate = !isMine && box.dataset.mixed !== undefined;
    }
    if (set.matches('.piu-range')) PIU.paint(set); if (set.matches('.piu-picks')) PIU.named(set);
    if (wentBack) set.dispatchEvent(new CustomEvent('settled', { bubbles: true }));
  };
  const hold = set => { note(set); return stateOf(set).told; };
  Object.assign(PIU, { settle, hold });
  const tell = (box, set) => box.dispatchEvent(new CustomEvent('picked', { bubbles: true, detail: { number: stateOf(set).told } }));
  document.addEventListener('change', e => { const set = e.target.matches?.(PICK) && setOf(e.target); if (e.target.matches?.(LIST)) shown(e.target); if (set) note(set); }, true);
  addEventListener('change', e => { const set = e.target.matches?.(PICK) && setOf(e.target); if (set) tell(e.target, set); });
  new MutationObserver(seen => new Set(seen.map(({ target }) => setOf(target))).forEach(set => { if (set) settle(set); }))
    .observe(document, { subtree: true, attributes: true, attributeFilter: ['data-picks', 'data-drawings', 'data-on', 'data-mixed'] });
  PIU.afterADrop(() => {
    const unheard = all(SET).map(set => [set, stateOf(set).told]).filter(([set, told]) => +set.dataset.picks < told);
    setTimeout(() => { for (const [set, told] of unheard) if (stateOf(set).told === told) { stateOf(set).told = +set.dataset.picks; settle(set); } }, SOON);
  });

  PIU.arrives('.piu-check > input[data-mixed]', box => { box.indeterminate = true; });
  document.addEventListener('click', e => { if (e.target.closest?.('.piu-check .piu-help') && !e.target.closest('a')) e.preventDefault(); });

  addEventListener('click', e => {
    const by = e.target.closest?.('.piu-choices > .label [data-turns]'), set = by?.closest('.piu-choices'); if (!set || by.matches(':disabled, [aria-disabled=true]')) return;
    const ticks = all(TICK, set), boxes = ticks.filter(box => !box.disabled), on = by.dataset.turns === 'on', isNeeded = !on && set.matches('[data-one-stays]') && !ticks.some(box => box.disabled && box.checked);
    boxes.forEach((box, at) => { box.checked = on || isNeeded && at === 0; }); set.toggleAttribute('data-staying', isNeeded); if (boxes.length && set.matches(SET)) { note(set); tell(boxes[0], set); }
  });
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${TICK}, [data-stays]`), set = by?.closest('[data-one-stays]'); if (!set) return;
    const isLast = by.dataset.stays !== undefined || !by.checked && !all(TICK, set).some(box => box.checked); set.toggleAttribute('data-staying', isLast); if (isLast) e.preventDefault();
  }, true);

  for (const type of ['click', 'input']) document.addEventListener(type, e => {
    const line = e.target.closest?.('.piu-radios .piu-check .piu-box')?.closest('.piu-check'); if (!line) return;
    if (type === 'click') e.preventDefault(); const radio = line.querySelector(':scope > input'); if (!radio.checked) radio.click();
  });

  const RADIO = ':is(.piu-seg, .piu-cards, .piu-mix) input[type=radio]'; let focused = null;
  document.addEventListener('pointerdown', () => { focused = null; }, true);
  document.addEventListener('focusin', ({ target }) => { focused = target.matches(RADIO) ? target : null; });
  PIU.arrives(RADIO, box => { if (focused && !focused.isConnected && box.name === focused.name && box.value === focused.value && document.activeElement === document.body) box.focus({ preventScroll: true }); });

  PIU.arrives('.piu-seg[data-remember]', seg => { const was = PIU.kept(seg.dataset.remember), box = was === null ? null : all(TICK, seg)[+was]; if (box && !box.checked) box.click(); });
  document.addEventListener('change', e => { const seg = e.isTrusted && e.target.closest?.('.piu-seg[data-remember]'); if (seg) PIU.keep(seg.dataset.remember, String(all(TICK, seg).indexOf(e.target))); });

  PIU.arrives(`${LIST} option:checked .pic *, ${LIST} option.gone`, part => { const list = part.closest(LIST), { value } = list; list.value = value; });
  if (!CSS.supports('appearance', 'base-select')) PIU.arrives(`${LIST} option[data-words]`, row => { row.label = row.dataset.words; });
  document.addEventListener('click', e => { const list = e.target.closest?.('.piu-field[data-inline] > .label')?.parentElement.querySelector(`${LIST}:enabled`); if (list) try { list.showPicker(); } catch { } });

  const CONTROL = '.piu-setting[data-saved] > .control', OPENS = '[popovertarget], [command], [aria-expanded]', again = new WeakMap(), nameOf = by => by.getAttribute('aria-label') ?? (by.labels?.[0] ?? by).textContent;
  const remember = by => { const control = by && !by.matches('[data-local], [aria-disabled=true]') && by.closest(`dialog, ${CONTROL}`); if (control && control.matches(CONTROL)) again.set(control, { by, name: nameOf(by), value: by.value }); };
  document.addEventListener('change', e => remember(e.target), true);
  document.addEventListener('click', e => remember(e.target.closest?.(`button:not(${OPENS})`)), true);
  document.addEventListener('folderpicked', e => remember(e.target.querySelector(`.lv[data-folder="${CSS.escape(e.detail.folder)}"]`)), true);
  const theOneAgain = control => {
    const { by, name } = again.get(control) ?? {}; if (by?.isConnected) return by;
    return by && all(by.localName, control).find(each => nameOf(each) === name) || control.querySelector(OPENS);
  };
  document.addEventListener('click', e => {
    const control = e.target.closest?.('[data-resend]')?.closest('.piu-setting').querySelector(':scope > .control'), by = control && theOneAgain(control); if (!by) return;
    const shut = by.closest('[popover]:not(:popover-open)'); (by.hidden ? by.parentElement.querySelector(':scope > button') : shut ? PIU.openerOf(shut) : by)?.focus({ preventScroll: true });
    if (by.matches(`${TICK}, button`)) { by.click(); return; }
    by.value = again.get(control).value; for (const type of ['input', 'change']) by.dispatchEvent(new Event(type, { bubbles: true }));
  });
})();
(() => {
  let left = [];
  const back = () => { for (const [link, mark] of left.splice(0).reverse()) if (link) { if (mark === null) link.removeAttribute('aria-current'); else link.setAttribute('aria-current', mark); } };
  const move = (from, to, mark) => { const was = [from, to].map(link => [link, link?.getAttribute('aria-current')]); from?.removeAttribute('aria-current'); to?.setAttribute('aria-current', mark); return was; };
  document.addEventListener('click', e => {
    const to = e.target.closest?.(':is(.piu-seg, .piu-tabs, .piu-chips) a[href]'); if (!to || to.target || e.defaultPrevented || !PIU.isPlain(e) || PIU.isFollowed(to)) return;
    e.preventDefault(); PIU.follow(to); back();
    const chip = to.matches('.piu-chip'), on = chip && to.hasAttribute('aria-current'), from = chip ? on ? to : null : to.parentElement.querySelector(':scope > [aria-current]');
    left = move(from, on ? null : to, chip ? 'true' : 'page');
  });
  addEventListener('pageshow', e => { if (e.persisted) back(); });
})();
(() => {
  const ROW = '.piu-tabs', PARTS = `${ROW}[role=tablist]`, SOON = 300, tabsOf = row => [...row.querySelectorAll(':scope > [role=tab]')], idOf = tab => tab.getAttribute('aria-controls'), partOf = tab => document.getElementById(idOf(tab));
  const states = new WeakMap(), stateOf = row => states.get(row) ?? states.set(row, { told: +row.dataset.picks || 0, mine: row.dataset.open }).get(row), pulled = new WeakSet();
  const middle = (row, isSmooth) => { const on = row.querySelector(':scope > :is([aria-current], [aria-selected=true])'); if (on) row.scrollTo({ left: on.offsetLeft - Math.max(0, row.clientWidth - on.offsetWidth) / 2, behavior: isSmooth && !PIU.calm() ? 'smooth' : 'instant' }); };
  const show = (row, id) => {
    const tabs = tabsOf(row), to = tabs.find(tab => idOf(tab) === id); if (!to) return; const isThere = partOf(to) !== null;
    for (const tab of tabs) {
      const on = tab === to, part = partOf(tab); tab.setAttribute('aria-selected', String(on)); if (on) tab.removeAttribute('tabindex'); else tab.tabIndex = -1; if (!part) continue;
      if (isThere) { part.hidden = !on; part.inert = false; part.removeAttribute('data-load'); } else if (!part.hidden) { part.inert = true; part.dataset.load = 'replacing'; }
    }
  };
  const settle = row => { const state = stateOf(row), heard = +row.dataset.picks; state.told = Math.max(state.told, heard); show(row, heard < state.told ? state.mine : row.dataset.open); };
  document.addEventListener('click', e => {
    const tab = e.target.closest?.(`${PARTS} > [role=tab]`), row = tab?.parentElement; if (!tab) return;
    const state = stateOf(row); state.mine = idOf(tab); if (row.dataset.picks !== undefined) state.told++; show(row, state.mine); pulled.delete(row); middle(row, true);
    if (row.closest('[data-offline]')) e.stopImmediatePropagation();
  });
  document.addEventListener('keydown', e => {
    const tab = e.target.closest?.(`${PARTS} > [role=tab]`); if (!tab || e.altKey || e.ctrlKey || e.metaKey) return;
    const tabs = tabsOf(tab.parentElement), at = tabs.indexOf(tab), to = { ArrowRight: tabs[(at + 1) % tabs.length], ArrowLeft: tabs.at(at - 1), Home: tabs[0], End: tabs.at(-1) }[e.key];
    if (!to) return; e.preventDefault(); to.focus({ preventScroll: true }); if (to !== tab) to.click();
  });
  new MutationObserver(seen => new Set(seen.map(({ target }) => target)).forEach(row => { if (row.matches(PARTS)) settle(row); })).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-picks', 'data-open'] });
  PIU.arrives('[role=tabpanel]', part => { const row = document.getElementById(part.getAttribute('aria-labelledby'))?.closest(`${PARTS}[data-picks]`); if (row) settle(row); });
  document.addEventListener('components-reconnect-state-changed', e => {
    if (e.detail.state === 'hide') setTimeout(() => document.querySelectorAll(`${PARTS}[data-picks]`).forEach(row => { const state = stateOf(row); if (+row.dataset.picks < state.told) { state.told = +row.dataset.picks; tabsOf(row).find(tab => idOf(tab) === state.mine)?.click(); } }), SOON);
  }, true);

  const sizes = new ResizeObserver(seen => { const rows = new Set(seen.filter(({ target }) => !pulled.has(target.parentElement)).map(({ target }) => target.closest(ROW))); requestAnimationFrame(() => rows.forEach(row => { if (row) middle(row); })); });
  PIU.arrives(ROW, row => {
    middle(row); for (const each of [row, ...row.children]) sizes.observe(each);
    for (const type of ['pointerdown', 'wheel', 'focusin']) row.addEventListener(type, () => { pulled.add(row); }, { passive: true });
  });
  PIU.arrives('.piu-chips[data-rail]', rail => {
    const on = rail.querySelector(':scope > :is(:has(:checked), [aria-current])'); if (!on) return; let isTouched = false;
    const go = () => { if (!isTouched) rail.scrollLeft = on.offsetLeft - rail.offsetLeft - 44; }; go(); void document.fonts.ready.then(go);
    for (const type of ['pointerdown', 'wheel', 'keydown']) rail.addEventListener(type, () => { isTouched = true; }, { once: true, passive: true });
  });
  document.addEventListener('focusin', e => { const to = e.target.closest?.(`${ROW} > *, .piu-chips[data-rail] > *`); if (to && e.target.matches(':focus-visible')) to.scrollIntoView({ block: 'nearest', inline: 'nearest' }); });
})();
