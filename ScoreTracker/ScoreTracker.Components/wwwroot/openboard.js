(() => {
  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-earlier > [data-rest]'); if (!by || by.hidden) return;
    const box = by.parentElement, list = box.querySelector(':scope > ul'), kept = box.querySelector(':scope > template'), was = [...list.children], waited = was.filter(line => line.hidden);
    const isOut = part => part.dataset.whose !== undefined && !part.dataset.whose.split(' ').includes(box.dataset.narrowed);
    const rest = kept ? [...kept.content.children, ...kept.children].map(line => line.cloneNode(true)) : [];
    for (const line of rest) list.insertBefore(line, was.find(other => Number(other.dataset.at) > Number(line.dataset.at)) ?? null);
    for (const line of was) if (line.dataset.later) { line.dataset.whose += ` ${line.dataset.later}`; line.removeAttribute('data-later'); }
    for (const part of list.querySelectorAll('[data-whose]')) part.hidden = isOut(part);
    for (const button of box.querySelectorAll(':scope > [data-rest]')) { button.removeAttribute('data-whose'); button.hidden = true; }
    const next = [...list.children].find(line => !line.hidden && (waited.includes(line) || rest.includes(line))); if (!next) return;
    const to = next.querySelector('a') ?? next; if (to === next) to.tabIndex = -1; to.focus({ preventScroll: true });
  });

  const BY = '.piu-openboard > .after > [data-rows]', brought = new WeakSet();
  document.addEventListener('click', e => {
    const by = e.target.closest?.(BY); if (!by) return;
    const board = by.closest('.piu-openboard'), box = board.querySelector('.piu-boardbox[data-narrowed]'), list = box.querySelector('.piu-board'), kept = box.querySelector(':scope > template'), rows = [...list.querySelectorAll(':scope > .row')], shown = rows.filter(row => !row.hidden);
    if (kept && !brought.has(kept)) { brought.add(kept); for (const row of [...kept.content.children, ...kept.children]) list.insertBefore(row.cloneNode(true), rows[row.dataset.after] ?? null); }
    for (const { dataset } of board.querySelectorAll('[data-else]')) [dataset.whose, dataset.else] = [dataset.else, dataset.whose];
    PIU.narrow(board, box.dataset.narrowed);
    const next = [...list.querySelectorAll(':scope > .row')].find(row => !row.hidden && !shown.includes(row) && row.querySelector('a')); if (next) next.querySelector('a').focus({ preventScroll: true }); else [...board.querySelectorAll(BY)].find(other => !other.hidden).focus();
  });
})();
