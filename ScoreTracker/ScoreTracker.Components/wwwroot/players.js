(() => {
  const OPEN = '.piu-board .open[aria-controls]', FIND = '.piu-boardbox > .top input[type=search]', LIT = 1500, BOARDS = '.piu-boardbox';
  const turn = (by, open) => { by.setAttribute('aria-expanded', String(open)); const more = document.getElementById(by.getAttribute('aria-controls')); if (more) more.hidden = !open; };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(OPEN); if (!by) return; const open = by.getAttribute('aria-expanded') !== 'true';
    for (const other of by.closest('.piu-board').querySelectorAll('.open[aria-expanded=true]')) if (other !== by) turn(other, false); turn(by, open);
  });

  const light = row => {
    row.style.position = 'static'; row.scrollIntoView({ block: 'center', behavior: 'instant' }); row.style.position = '';
    row.dataset.lit = ''; setTimeout(() => { row.removeAttribute('data-lit'); }, LIT); (row.querySelector('.open') ?? row.querySelector('a.piu-player'))?.focus({ preventScroll: true });
  };
  const seek = ({ board, who }) => PIU.goTo(() => {
    const rows = [...document.querySelectorAll(BOARDS)[board]?.querySelectorAll('.piu-board > .row:not(.pinned):not(:has(.go))') ?? []];
    return rows.find(row => who === null ? row.matches('[data-mark=you]') : row.querySelector('.piu-player > .name')?.textContent === who);
  }, light);
  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-board .go'); if (!by || !PIU.isPlain(e)) return;
    const way = { board: [...document.querySelectorAll(BOARDS)].indexOf(by.closest(BOARDS)), who: by.closest('.pinned') ? null : by.dataset.wayTo }; if (by.matches('a')) PIU.carry(way); seek(way);
  });
  if (PIU.carried?.board >= 0) seek(PIU.carried);

  document.addEventListener('keydown', e => {
    const box = e.target.closest?.(FIND); if (!box || e.isComposing) return;
    if (e.key === 'Enter') { e.preventDefault(); const board = box.closest(BOARDS), words = box.value.trim(); if (words) PIU.goTo(() => board.dataset.found === words ? board.querySelector('.piu-board .go') : null, go => go.click()); }
    if (e.key === 'Escape' && box.value) { e.preventDefault(); e.stopPropagation(); box.value = ''; box.dispatchEvent(new Event('input', { bubbles: true })); }
  });
})();
