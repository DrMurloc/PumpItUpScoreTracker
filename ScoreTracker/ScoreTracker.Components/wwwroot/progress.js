(() => {
  const STEP = '.piu-ladder .step', stepsOf = step => [...step.closest('.piu-ladder').querySelectorAll('.step')], middle = at => at.left + at.width / 2;
  const onAnotherLine = (steps, here, way) => {
    const there = steps.map(step => ({ step, at: step.getBoundingClientRect() })).filter(({ at }) => way < 0 ? at.bottom <= here.top : at.top >= here.bottom), tops = there.map(({ at }) => at.top), line = way < 0 ? Math.max(...tops) : Math.min(...tops);
    return there.filter(({ at }) => Math.abs(at.top - line) < 4).sort((a, b) => Math.abs(middle(a.at) - middle(here)) - Math.abs(middle(b.at) - middle(here)))[0]?.step;
  };
  document.addEventListener('keydown', e => {
    const step = e.target.closest?.(STEP); if (!step || e.ctrlKey || e.metaKey || e.altKey) return;
    const steps = stepsOf(step), at = steps.indexOf(step), here = step.getBoundingClientRect();
    const to = { ArrowRight: () => steps[at + 1], ArrowLeft: () => steps[at - 1], ArrowDown: () => onAnotherLine(steps, here, 1), ArrowUp: () => onAnotherLine(steps, here, -1), Home: () => steps[0], End: () => steps.at(-1) }[e.key]; if (!to) return;
    e.preventDefault(); to()?.focus();
  });
  document.addEventListener('focusin', e => { const step = e.target.closest?.(STEP); if (step) stepsOf(step).forEach(each => { each.tabIndex = each === step ? 0 : -1; }); });
})();
