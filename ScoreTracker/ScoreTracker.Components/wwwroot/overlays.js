(() => {
  const open = () => [...document.querySelectorAll('.piu-float[popover]:popover-open')];
  document.addEventListener('focusin', e => { for (const box of open()) if (box.popover !== 'manual' && !box.contains(e.target) && !PIU.openerOf(box)?.contains(e.target)) box.hidePopover(); });

  let due = 0;
  const follow = e => {
    const pane = e.target instanceof Element ? e.target : null; if (due || pane?.closest('.piu-float')) return;
    due = requestAnimationFrame(() => {
      due = 0;
      for (const box of open()) {
        const by = PIU.openerOf(box); if (!by) continue;
        const at = by.getBoundingClientRect(), seen = pane?.contains(by) ? pane.getBoundingClientRect() : { top: 0, bottom: innerHeight };
        if (at.bottom < Math.max(0, seen.top) || at.top > Math.min(innerHeight, seen.bottom)) box.hidePopover(); else PIU.place(box, by);
      }
    });
  };
  document.addEventListener('scroll', follow, { capture: true, passive: true }); addEventListener('resize', follow);
})();
