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
})();
