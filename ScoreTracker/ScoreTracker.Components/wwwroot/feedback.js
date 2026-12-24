(() => {
  const ACTS = ':is(button, select, input:is([type=checkbox], [type=radio], [type=range])):is([class*="piu-"], [class*="piu-"] *)', HERE = '[commandfor], [popovertarget], [data-local], [data-local] *, [role=tab], [aria-busy=true], :disabled';
  const quiet = el => {
    if (el.dataset.waits !== undefined || el.matches(HERE)) return;
    el.dataset.waits = el.getAttribute('aria-disabled') || ''; el.setAttribute('aria-disabled', 'true');
    const words = el.matches('.piu-btn[data-kind=primary]') && document.querySelector('template[data-waiting]'); if (!words) return;
    for (const own of el.children) own.setAttribute('hidden', ''); el.append(...[...words.content.cloneNode(true).children].map(x => { x.dataset.lineMark = ''; return x; }));
  };
  const wake = el => {
    if (el.closest('[data-offline]')) return;
    if (el.dataset.waits) el.setAttribute('aria-disabled', el.dataset.waits); else el.removeAttribute('aria-disabled'); el.removeAttribute('data-waits');
    if (el.querySelector(':scope > [data-line-mark]')) for (const x of [...el.children]) if (x.dataset.lineMark === undefined) x.removeAttribute('hidden'); else x.remove();
  };
  new MutationObserver(all => all.forEach(({ target }) => { if (target.hasAttribute('data-offline')) target.querySelectorAll(ACTS).forEach(quiet); else target.querySelectorAll('[data-waits]').forEach(wake); }))
    .observe(document, { subtree: true, attributes: true, attributeFilter: ['data-offline'] });
  PIU.arrives(ACTS, el => { if (el.closest('[data-offline]')) quiet(el); });

  document.addEventListener('click', e => { if (!e.target.closest?.('[data-waits]')) return; e.preventDefault(); e.stopImmediatePropagation(); }, true);
  document.addEventListener('keydown', e => { if (e.target.matches?.('select[data-waits], input[type=range][data-waits]') && !/^(Tab|Escape|Shift)$/.test(e.key)) e.preventDefault(); }, true);
})();
