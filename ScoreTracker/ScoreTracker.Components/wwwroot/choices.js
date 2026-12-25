(() => {
  const BOX = '.piu-check > input[type=checkbox]', show = box => { box.indeterminate = box.dataset.mixed !== undefined; };
  PIU.arrives(`${BOX}[data-mixed]`, show);
  new MutationObserver(all => all.forEach(({ target }) => { if (target.matches(BOX)) show(target); })).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-mixed'] });
  document.addEventListener('click', e => { if (e.target.closest?.('.piu-check .piu-help') && !e.target.closest('a')) e.preventDefault(); });
})();
