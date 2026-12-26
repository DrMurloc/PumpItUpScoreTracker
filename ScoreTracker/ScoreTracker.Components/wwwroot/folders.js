(() => {
  const PICKER = '.piu-folderpicker[value]', LATER = 250, all = (what, within) => [...within.querySelectorAll(what)], boxOf = el => el.getBoundingClientRect();
  const levelOf = code => +code.replace(/^\D+/, ''), typeOf = code => /^[a-z]+/.exec(code)[0], isOff = by => by.disabled || by.getAttribute('aria-disabled') === 'true', isLink = by => by.matches('a');
  const states = new WeakMap(), stateOf = picker => states.get(picker) ?? states.set(picker, { at: picker.getAttribute('value'), sent: 0, soon: 0 }).get(picker);
  const cellOf = (picker, code) => picker.querySelector(`.lv[data-folder="${CSS.escape(code)}"]`), free = (picker, type) => all(`.levels[data-type=${type}] > .lv`, picker).filter(cell => !isOff(cell));
  const nearest = (cells, far) => [...cells].sort((a, b) => Math.abs(far(a)) - Math.abs(far(b)))[0];
  const beside = (picker, code, by) => code === 'all' ? null : free(picker, typeOf(code)).filter(cell => (levelOf(cell.dataset.folder) - levelOf(code)) * by > 0).at(by > 0 ? 0 : -1) ?? null;
  const write = (el, words) => { if (el.firstChild?.nodeType !== Node.TEXT_NODE) el.prepend(''); el.firstChild.nodeValue = words; };

  const show = (picker, code, by = 0) => {
    const cell = cellOf(picker, code), what = picker.querySelector('.what'), picture = what.querySelector('img'), instead = what.querySelector('[data-instead]');
    stateOf(picker).at = code; if (!cell) return;
    if (picture && cell.dataset.pic) { picture.src = cell.dataset.pic; instead.dataset.none = typeOf(code).replace('hd', 'd'); write(instead.firstElementChild, cell.dataset.brief); }
    write(what.querySelector(':scope > b'), cell.dataset.name); picker.querySelector('[role=status]').textContent = cell.getAttribute('aria-label') ?? cell.dataset.name;
    for (const step of all('.step', picker)) {
      const to = beside(picker, code, +step.dataset.walk)?.dataset; write(step.querySelector('.to'), to?.brief ?? '');
      step.setAttribute('aria-label', to ? step.dataset.says.replace('{0}', to.name) : step.dataset.none); if (to) step.removeAttribute('aria-disabled'); else step.setAttribute('aria-disabled', 'true');
      if (isLink(step)) { const next = to && cellOf(picker, to.folder).getAttribute('href'); if (next) { step.setAttribute('href', next); step.removeAttribute('role'); } else { step.removeAttribute('href'); step.setAttribute('role', 'link'); } }
    }
    for (const each of all('.lv[aria-current]', picker)) each.removeAttribute('aria-current'); cell.setAttribute('aria-current', 'true');
    if (by && !PIU.calm()) what.animate([{ translate: `${by * 14}px 0`, opacity: 0 }, { translate: '0 0', opacity: 1 }], { duration: 160, easing: 'cubic-bezier(.2,.8,.2,1)' });
  };
  const paneOf = el => { for (let pane = el.parentElement; pane && pane !== document.body; pane = pane.parentElement) if (/auto|scroll/.test(getComputedStyle(pane).overflowY)) return pane; return document.scrollingElement; };
  const toTheTop = picker => { if (picker.dataset.stuck === undefined) return; const held = boxOf(picker).top; picker.style.position = 'static'; const own = boxOf(picker).top; picker.style.position = ''; paneOf(picker).scrollBy({ top: own - held, behavior: 'instant' }); };
  const tell = picker => { const state = stateOf(picker), cell = cellOf(picker, state.at); clearTimeout(state.soon); state.soon = 0; if (cell && isLink(cell)) { PIU.follow(cell); return; } state.sent++; toTheTop(picker); picker.dispatchEvent(new CustomEvent('folderpicked', { bubbles: true, detail: { folder: state.at, number: state.sent } })); };
  const walk = (picker, by) => {
    const state = stateOf(picker), to = beside(picker, state.at, by); if (!to || picker.querySelector('.now').getAttribute('aria-disabled') === 'true') return;
    show(picker, to.dataset.folder, by); clearTimeout(state.soon); state.soon = setTimeout(tell, PIU.isOnItsWay() ? 0 : LATER, picker);
  };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${PICKER} :is(button, a)`), picker = by?.closest(PICKER); if (!picker || isOff(by)) return;
    if (isLink(by)) { if (!PIU.isPlain(e) || PIU.isFollowed(by)) return; e.preventDefault(); }
    if (by.matches('.step')) { walk(picker, +by.dataset.walk); return; } if (!by.matches('.lv')) return;
    by.closest('[popover]:popover-open')?.hidePopover(); if (by.dataset.folder !== stateOf(picker).at) { show(picker, by.dataset.folder); tell(picker); }
  });
  const answered = new MutationObserver(seen => { for (const picker of new Set(seen.map(x => x.target))) { const state = stateOf(picker); if (!state.soon && +picker.dataset.heard >= state.sent && picker.getAttribute('value') !== state.at) show(picker, picker.getAttribute('value')); } });
  addEventListener('pageshow', e => { if (e.persisted) for (const picker of all(PICKER, document)) show(picker, picker.getAttribute('value')); });
  PIU.arrives(PICKER, picker => answered.observe(picker, { attributes: true, attributeFilter: ['value', 'data-heard'] }));

  const stopAt = (levels, at) => all('.lv', levels).forEach(cell => { cell.tabIndex = cell === at ? 0 : -1; }), entryOf = levels => { const cells = all('.lv', levels).filter(cell => !isOff(cell)); return cells.find(cell => cell.matches('[aria-current], [aria-pressed=true]')) ?? cells[0]; };
  let typed = '', last = 0;
  document.addEventListener('keydown', e => {
    const picker = e.target.closest?.('.piu-folderpicker'), by = e.target, key = e.key; if (!picker || e.altKey || e.ctrlKey || e.metaKey || e.isComposing) return;
    if (key === ' ' && by.matches('a.step, a.lv')) { e.preventDefault(); by.click(); return; }
    if (by.matches('.in > :is(.step, .now)')) {
      const way = { ArrowLeft: -1, ArrowRight: 1 }[key]; if (way) { e.preventDefault(); walk(picker, way); } else if (key === 'ArrowDown' && by.matches('[popovertarget]')) { e.preventDefault(); by.click(); }
      return;
    }
    if (!by.matches('.lv, .types input')) return;
    const kinds = all('.types input', picker).filter(kind => !kind.disabled), kind = kinds.findIndex(each => each.checked), levels = picker.querySelector(kinds[kind] ? `.levels[data-type=${kinds[kind].value}]` : '.levels'), cells = all('.lv', levels).filter(cell => !isOff(cell)), at = cells.indexOf(by), here = boxOf(by); let to = null;
    if (/^Page(Up|Down)$/.test(key)) {
      e.preventDefault(); const next = kinds[kind + (key === 'PageDown' ? 1 : -1)]; if (!next) return; next.checked = true;
      to = by.matches('input') ? next : nearest(free(picker, next.value), cell => levelOf(cell.dataset.folder) - (levelOf(by.dataset.folder) || 0));
    } else if (by.matches('input')) return;
    else if (/^\d$/.test(key)) { typed = e.timeStamp - last < 900 ? typed + key : key; last = e.timeStamp; to = cells.find(cell => levelOf(cell.dataset.folder) === +typed) ?? cells.find(cell => levelOf(cell.dataset.folder) === +key); }
    else if (/^Arrow(Up|Down)$/.test(key)) {
      e.preventDefault(); const there = [...cells, picker.querySelector('.every')].filter(cell => cell && (key === 'ArrowUp' ? boxOf(cell).bottom <= here.top + 1 : boxOf(cell).top >= here.bottom - 1)), line = nearest(there, cell => boxOf(cell).top - here.top);
      to = line && nearest(there.filter(cell => Math.abs(boxOf(cell).top - boxOf(line).top) < 2), cell => boxOf(cell).left - here.left);
    } else if (/^(Arrow(Left|Right)|Home|End)$/.test(key)) { e.preventDefault(); to = { ArrowLeft: cells[at - 1], ArrowRight: cells[at + 1], Home: cells[0], End: cells.at(-1) }[key]; }
    if (!to) return; const own = to.closest('.levels'); if (own) stopAt(own, to); to.focus();
  });

  const openedOf = e => { const box = e.target; return e.newState === 'open' && box.matches?.(`${PICKER} > [popover]`) ? box.closest(PICKER) : null; };
  document.addEventListener('beforetoggle', e => {
    const picker = openedOf(e), code = picker && stateOf(picker).at, kind = code && code !== 'all' && picker.querySelector(`.types input[value=${typeOf(code)}]`); if (kind) kind.checked = true;
  }, true);
  document.addEventListener('toggle', e => {
    const picker = openedOf(e); if (!picker) return; all('.levels', picker).forEach(levels => stopAt(levels, entryOf(levels)));
    (picker.querySelector('.lv[aria-current]:not(:disabled)') ?? all('.lv[tabindex="0"]', picker).find(cell => cell.checkVisibility({ visibilityProperty: true })))?.focus({ preventScroll: true });
  }, true);
  document.addEventListener('scroll', e => {
    const pane = e.target === document ? document.scrollingElement : e.target, top = e.target === document ? 0 : boxOf(pane).top + pane.clientTop;
    for (const picker of all(PICKER, pane)) picker.toggleAttribute('data-stuck', pane.scrollTop > 0 && Math.abs(boxOf(picker).top - top - parseFloat(getComputedStyle(picker).top)) < 1.5);
  }, { capture: true, passive: true });
})();
