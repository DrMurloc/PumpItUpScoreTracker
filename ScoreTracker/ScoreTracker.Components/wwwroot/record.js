(() => {
  const SET = '.piu-picks', PICK = `${SET} .pick > input`, held = new WeakMap(), setOf = pick => pick.closest(SET), picksOf = set => [...set.querySelectorAll('.pick > input')];
  const named = set => {
    const on = picksOf(set).find(pick => pick.checked); held.set(set, on);
    for (const words of set.querySelectorAll(':scope > .label > .said > [data-of]')) words.hidden = words.dataset.of !== on?.value;
  };
  const letGo = pick => { const set = setOf(pick); pick.checked = false; named(set); set.querySelector('[data-none]').dispatchEvent(new Event('change', { bubbles: true })); };
  addEventListener('change', e => { if (e.target.matches?.(PICK) && !e.target.checked) e.stopImmediatePropagation(); }, true);
  document.addEventListener('change', e => { if (e.target.matches?.(PICK)) named(setOf(e.target)); });
  document.addEventListener('click', e => { if (e.target.matches?.(PICK) && held.get(setOf(e.target)) === e.target) letGo(e.target); });

  const middle = pick => { const { left, top, width, height } = pick.getBoundingClientRect(); return { x: left + width / 2, y: top + height / 2 }; };
  const beyond = (pick, picks, by) => {
    const { x, y } = middle(pick), far = other => { const at = middle(other); return [Math.abs(at.y - y), Math.abs(at.x - x)]; };
    return picks.filter(other => (middle(other).y - y) * by > 4).map(other => [other, ...far(other)]).sort((a, b) => a[1] - b[1] || a[2] - b[2])[0]?.[0];
  };
  document.addEventListener('keydown', e => {
    const pick = e.target; if (!pick.matches?.(PICK) || e.ctrlKey || e.metaKey || e.altKey) return;
    if ([' ', 'Backspace', 'Delete'].includes(e.key) && pick.checked) { e.preventDefault(); letGo(pick); return; }
    const along = { ArrowLeft: -1, ArrowRight: 1 }[e.key], down = { ArrowUp: -1, ArrowDown: 1 }[e.key]; if (!along && !down && e.key !== 'Home' && e.key !== 'End') return;
    e.preventDefault(); const picks = picksOf(setOf(pick)).filter(each => !each.disabled), at = picks.indexOf(pick), isOneRow = new Set(picks.map(each => Math.round(middle(each).y))).size === 1;
    const to = e.key === 'Home' ? picks[0] : e.key === 'End' ? picks.at(-1) : down && !isOneRow ? beyond(pick, picks, down) : picks[(at + (along ?? down) + picks.length) % picks.length];
    if (!to || to === pick) return; to.focus(); if (!to.checked) to.click();
  });
  PIU.named = named;
  PIU.arrives(SET, named);
})();
