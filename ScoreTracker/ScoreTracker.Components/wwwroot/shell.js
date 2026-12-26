(() => {
  const root = document.documentElement, DOCK = '.piu-dock:not([data-inline])', FEET = `:is(${DOCK}, .piu-page > .piu-savebar:not([data-inline]))`, OPEN = 'dialog:modal, :popover-open:not([popover=manual])', FIELD = 'input:not([type=checkbox], [type=radio], [type=range], [type=file]), textarea, [contenteditable=true]';
  const view = window.visualViewport, scrollers = new WeakMap(), from = new WeakMap(); let tall = 0, wide = 0;
  const scrollerOf = el => { for (let box = el.parentElement; box && box !== document.body; box = box.parentElement) if (/auto|scroll/.test(getComputedStyle(box).overflowY)) return box; return root; };
  const covers = foot => foot.offsetHeight ? foot.offsetHeight + parseFloat(getComputedStyle(foot).bottom) : 0, feetOf = scroller => [...document.querySelectorAll(FEET)].filter(foot => scrollers.get(foot) === scroller);
  const measure = foot => { const scroller = scrollers.get(foot), high = Math.max(0, ...feetOf(scroller).map(covers)); if (high) scroller.style.setProperty('--dock', `${high}px`); else scroller.style.removeProperty('--dock'); };
  const sizes = new ResizeObserver(seen => seen.forEach(({ target }) => measure(target)));

  const keys = () => {
    if (view.width !== wide) { wide = view.width; tall = 0; } tall = Math.max(tall, view.height);
    const isUp = document.activeElement?.matches(FIELD) && view.scale < 1.05 && view.height < tall * .75; root.toggleAttribute('data-keys', isUp);
    root.style.setProperty('--keys', isUp ? `${Math.max(0, Math.round(innerHeight - view.height - view.offsetTop))}px` : '0px');
  };
  const turned = dock => { measure(dock); if (dock.dataset.focus === undefined) from.get(dock)?.focus({ preventScroll: true }); else { from.set(dock, document.activeElement); dock.querySelector('.out').focus({ preventScroll: true }); } };
  const goBack = dock => { dock.removeAttribute('data-focus'); PIU.tell(dock, dock.id, false); };
  const setUp = () => {
    for (const type of ['resize', 'scroll']) view?.addEventListener(type, keys);
    document.addEventListener('click', e => { const dock = e.target.closest?.('.piu-dock[data-focus] > .in > .out')?.closest(DOCK); if (dock) goBack(dock); });
    document.addEventListener('keydown', e => { const dock = document.querySelector(`${DOCK}[data-focus]`); if (dock && e.key === 'Escape' && !e.defaultPrevented && !e.target.matches?.(FIELD) && !document.querySelector(OPEN)) goBack(dock); });
  };
  let isSetUp = false; const focuses = new MutationObserver(seen => new Set(seen.map(({ target }) => target)).forEach(turned));
  PIU.arrives(FEET, foot => {
    if (!isSetUp) { isSetUp = true; setUp(); } scrollers.set(foot, scrollerOf(foot)); sizes.observe(foot); if (foot.matches(DOCK)) focuses.observe(foot, { attributes: true, attributeFilter: ['data-focus'] });
  });
})();
