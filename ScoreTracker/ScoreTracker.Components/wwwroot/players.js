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
    const box = e.target.closest?.(FIND); if (!box || e.key !== 'Enter' || e.keyCode === 229) return;
    e.preventDefault(); const board = box.closest(BOARDS), words = box.value.trim(); if (words) PIU.goTo(() => board.dataset.found === words ? board.querySelector('.piu-board .go') : null, go => go.click());
  });
})();
(() => {
  const BESIDE = '.lies:not([data-pos=now])', EASE = 'cubic-bezier(.2,.8,.2,1)', FURTHEST = 400;
  const all = (what, within) => [...within.querySelectorAll(what)], has = (whose, group) => whose.split(' ').includes(group), topOf = row => row.getBoundingClientRect().top;
  const rowsOf = page => all('.piu-openboard .piu-board > .row:not([hidden])', page).filter(row => !row.closest(BESIDE));
  const closeUp = (page, was) => {
    for (const foot of all('.piu-openboard > .after', page).filter(foot => !foot.closest(BESIDE))) foot.animate([{ opacity: 0 }, { opacity: 0, offset: .55 }, { opacity: 1 }], 320);
    for (const [row, by] of rowsOf(page).map(row => [row, was.has(row) ? was.get(row) - topOf(row) : null])) {
      if (by === null) row.animate([{ opacity: 0 }, { opacity: 1 }], 220);
      else if (Math.abs(by) > 1) row.animate([{ translate: `0 ${Math.max(-FURTHEST, Math.min(FURTHEST, by))}px` }, { translate: '0 0' }], { duration: 260, easing: EASE });
    }
  };
  PIU.narrow = (page, group) => {
    const was = new Map(PIU.calm() ? [] : rowsOf(page).map(row => [row, topOf(row)]));
    for (const part of all('[data-narrowed]', page)) part.dataset.narrowed = group;
    for (const part of all('[data-whose]', page)) { const isOut = !has(part.dataset.whose, group); if (part.hidden !== isOut) part.hidden = isOut; }
    for (const part of [page, ...all('[data-looks]', page)]) {
      const [, looks] = JSON.parse(part.dataset.looks ?? '[]').find(([whose]) => has(whose, group)) ?? [];
      for (const [name, value] of Object.entries(looks ?? {})) if (value === null) part.removeAttribute(name); else if (part.getAttribute(name) !== value) part.setAttribute(name, value);
    }
    if (!PIU.calm()) closeUp(page, was);
  };
})();
