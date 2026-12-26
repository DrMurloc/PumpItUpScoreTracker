(() => {
  const TICK = 'input:is([type=radio], [type=checkbox])', LIST = 'select.piu-select', SLIDE = '.piu-range input[type=range]', PICK = `:is(${TICK}, ${LIST}, ${SLIDE})`, SET = '[data-picks]:not([role=tablist])', SOON = 300, all = (what, within = document) => [...within.querySelectorAll(what)];
  const states = new WeakMap(), setOf = el => el.closest?.(SET), boxesOf = set => all(PICK, set).filter(box => setOf(box) === set);
  const stateOf = set => states.get(set) ?? states.set(set, { told: +set.dataset.picks, mine: new Map() }).get(set);
  const shown = list => { list.parentElement.querySelectorAll(':scope > .pics > [data-of]').forEach(picture => { picture.hidden = picture.dataset.of !== list.value; }); if (list.hidden) PIU.paintMix(list); };
  const now = box => box.matches(TICK) ? box.checked : box.value, holds = box => box.matches(LIST) ? [...box.options].find(row => row.dataset.on !== undefined)?.value ?? '' : box.matches(SLIDE) ? box.dataset.on : box.dataset.on !== undefined;
  const put = (box, to) => { if (now(box) !== to) { if (box.matches(TICK)) box.checked = to; else box.value = to; } if (box.matches(LIST)) shown(box); };
  const note = set => { const state = stateOf(set); state.told++; state.mine = new Map(boxesOf(set).map(box => [box, now(box)])); };
  const settle = set => {
    if (set.querySelector(':scope > .track[data-held]')) return;
    const state = stateOf(set), heard = +set.dataset.picks; state.told = Math.max(state.told, heard);
    for (const box of boxesOf(set)) {
      const isMine = heard < state.told && state.mine.has(box); put(box, isMine ? state.mine.get(box) : holds(box)); if (box.matches(TICK)) box.indeterminate = !isMine && box.dataset.mixed !== undefined;
    }
    if (set.matches('.piu-range')) PIU.paint(set);
  };
  PIU.settle = settle;
  const tell = (box, set) => box.dispatchEvent(new CustomEvent('picked', { bubbles: true, detail: { number: stateOf(set).told } }));
  document.addEventListener('change', e => { const set = e.target.matches?.(PICK) && setOf(e.target); if (e.target.matches?.(LIST)) shown(e.target); if (set) note(set); }, true);
  addEventListener('change', e => { const set = e.target.matches?.(PICK) && setOf(e.target); if (set) tell(e.target, set); });
  new MutationObserver(seen => new Set(seen.map(({ target }) => setOf(target))).forEach(set => { if (set) settle(set); }))
    .observe(document, { subtree: true, attributes: true, attributeFilter: ['data-picks', 'data-drawings', 'data-on', 'data-mixed'] });
  document.addEventListener('components-reconnect-state-changed', e => {
    if (e.detail.state !== 'hide') return; const unheard = all(SET).map(set => [set, stateOf(set).told]).filter(([set, told]) => +set.dataset.picks < told);
    setTimeout(() => { for (const [set, told] of unheard) if (stateOf(set).told === told) { stateOf(set).told = +set.dataset.picks; settle(set); } }, SOON);
  }, true);

  PIU.arrives('.piu-check > input[data-mixed]', box => { box.indeterminate = true; });
  document.addEventListener('click', e => { if (e.target.closest?.('.piu-check .piu-help') && !e.target.closest('a')) e.preventDefault(); });

  addEventListener('click', e => {
    const by = e.target.closest?.('.piu-choices > .label [data-turns]'), set = by?.closest('.piu-choices'); if (!set || by.matches(':disabled, [aria-disabled=true]')) return;
    const boxes = all(TICK, set).filter(box => !box.disabled); for (const box of boxes) box.checked = by.dataset.turns === 'on'; if (boxes.length && set.matches(SET)) { note(set); tell(boxes[0], set); }
  });
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${TICK}, [data-stays]`), set = by?.closest('[data-one-stays]'); if (!set) return;
    const isLast = by.dataset.stays !== undefined || !by.checked && !all(TICK, set).some(box => box.checked); set.toggleAttribute('data-staying', isLast); if (isLast) e.preventDefault();
  }, true);

  PIU.arrives('.piu-seg[data-remember]', seg => { const was = PIU.kept(seg.dataset.remember), box = was === null ? null : all(TICK, seg)[+was]; if (box && !box.checked) box.click(); });
  document.addEventListener('change', e => { const seg = e.isTrusted && e.target.closest?.('.piu-seg[data-remember]'); if (seg) PIU.keep(seg.dataset.remember, String(all(TICK, seg).indexOf(e.target))); });

  PIU.arrives(`${LIST} option:checked .pic *, ${LIST} option.gone`, part => { const list = part.closest(LIST), { value } = list; list.value = value; });
  if (!CSS.supports('appearance', 'base-select')) PIU.arrives(`${LIST} option[data-words]`, row => { row.label = row.dataset.words; });
  document.addEventListener('click', e => { const list = e.target.closest?.('.piu-field[data-inline] > .label')?.parentElement.querySelector(`${LIST}:enabled`); if (list) try { list.showPicker(); } catch { } });

  const again = new WeakMap(), rowOf = el => el.closest?.('.piu-setting[data-saved]');
  document.addEventListener('change', e => { const row = rowOf(e.target); if (row) again.set(row, { box: e.target, value: e.target.value }); }, true);
  document.addEventListener('click', e => {
    const row = e.target.closest?.('[data-resend]') && rowOf(e.target); if (!row) return; const { box, value } = again.get(row) ?? {};
    if (!box?.isConnected) { row.querySelector('.control :is(button, a)')?.click(); return; }
    (box.hidden ? box.parentElement.querySelector(':scope > button') : box).focus({ preventScroll: true }); if (box.matches(TICK)) { box.click(); return; }
    box.value = value; for (const type of ['input', 'change']) box.dispatchEvent(new Event(type, { bubbles: true }));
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
  const states = new WeakMap(), stateOf = row => states.get(row) ?? states.set(row, { told: +row.dataset.picks || 0, mine: row.dataset.open }).get(row);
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
    const state = stateOf(row); state.mine = idOf(tab); if (row.dataset.picks !== undefined) state.told++; show(row, state.mine); middle(row, true);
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

  const sizes = new ResizeObserver(seen => { const rows = new Set(seen.map(({ target }) => target.closest(ROW))); requestAnimationFrame(() => rows.forEach(row => { if (row) middle(row); })); });
  PIU.arrives(ROW, row => { middle(row); for (const each of [row, ...row.children]) sizes.observe(each); });
  PIU.arrives('.piu-chips[data-rail]', rail => {
    const on = rail.querySelector(':scope > :is(:has(:checked), [aria-current])'); if (!on) return; let isTouched = false;
    const go = () => { if (!isTouched) rail.scrollLeft = on.offsetLeft - rail.offsetLeft - 44; }; go(); void document.fonts.ready.then(go);
    for (const type of ['pointerdown', 'wheel', 'keydown']) rail.addEventListener(type, () => { isTouched = true; }, { once: true, passive: true });
  });
  document.addEventListener('focusin', e => { const to = e.target.closest?.(`${ROW} > *, .piu-chips[data-rail] > *`); if (to && e.target.matches(':focus-visible')) to.scrollIntoView({ block: 'nearest', inline: 'nearest' }); });
})();
