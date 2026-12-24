(() => {
  const OPENS = '[data-unfold], .piu-formula', fit = new ResizeObserver(all => requestAnimationFrame(() => all.forEach(x => measure(x.target))));
  const measure = t => {
    if (t.getAttribute('aria-expanded') === 'true') return;
    const cut = t.scrollHeight > t.clientHeight + 1 || t.scrollWidth > t.clientWidth + 1, on = t.matches('[data-unfold]') ? { tabindex: 0, role: 'button', 'aria-expanded': false } : { tabindex: 0 };
    for (const name in on) if (cut) t.setAttribute(name, on[name]); else t.removeAttribute(name);
  };
  const flip = t => t.setAttribute('aria-expanded', String(t.getAttribute('aria-expanded') !== 'true'));
  document.addEventListener('click', e => { const t = e.target.closest?.('[data-unfold][aria-expanded]'); if (t && !String(getSelection())) flip(t); });
  document.addEventListener('keydown', e => { if ((e.key === 'Enter' || e.key === ' ') && e.target.matches?.('[data-unfold][aria-expanded]')) { e.preventDefault(); flip(e.target); } });
  new MutationObserver(all => all.forEach(({ target }) => { const t = target.parentElement?.closest(OPENS); if (t) measure(t); })).observe(document, { subtree: true, characterData: true });
  PIU.arrives(OPENS, t => { measure(t); fit.observe(t); });
  void document.fonts.ready.then(() => document.querySelectorAll(OPENS).forEach(measure));
})();
