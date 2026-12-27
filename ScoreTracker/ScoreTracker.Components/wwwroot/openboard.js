(() => {
  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-earlier > [data-rest]'); if (!by) return;
    const kept = by.parentElement.querySelector(':scope > template'), rest = [...kept.content.children, ...kept.children].map(line => line.cloneNode(true)); if (!rest.length) return;
    by.parentElement.querySelector(':scope > ul').append(...rest); by.hidden = true;
    const next = rest[0].querySelector('a') ?? rest[0]; if (next === rest[0]) next.tabIndex = -1; next.focus({ preventScroll: true });
  });
})();
