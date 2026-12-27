(() => {
  const FORM = '.piu-danger', GO = `${FORM} > .foot > .piu-btn`, PICKS = [':is(input:not([type=hidden]), select, textarea):not(:disabled, [hidden])', 'button:not(:disabled)'], AFTER_A_DROP = 400, all = () => document.querySelectorAll(FORM); let went = null;
  const partOf = (form, what) => form.querySelector(what), boxOf = form => partOf(form, ':scope > .foot > .agree input'), plain = word => word.normalize('NFKC').trim().toUpperCase();
  const isAgreed = form => { const box = boxOf(form), word = box.closest('[data-word]')?.dataset.word; return !box.disabled && (word === undefined ? box.checked : plain(box.value) === plain(word)); };
  const show = form => { const go = partOf(form, ':scope > .foot > .piu-btn'); if (go.matches('[aria-busy=true], [data-waits]')) return; if (isAgreed(form)) go.removeAttribute('aria-disabled'); else go.setAttribute('aria-disabled', 'true'); };
  const takeBack = form => { const box = boxOf(form); if (box.type === 'checkbox') box.checked = false; else box.value = ''; };
  const leadToWhatsMissing = form => {
    const box = boxOf(form), to = box.disabled ? PICKS.map(what => partOf(form, `:scope > .what ${what}`)).find(Boolean) : box, light = to?.closest('.piu-check, .piu-field') ?? to; if (!to) return;
    to.focus({ preventScroll: true }); light.scrollIntoView({ block: 'nearest', behavior: PIU.calm() ? 'instant' : 'smooth' }); light.removeAttribute('data-lit'); void light.offsetWidth; light.dataset.lit = '';
  };
  for (const type of ['input', 'change', 'click']) document.addEventListener(type, e => { const form = e.target.closest?.(FORM); if (!form) return; if (e.target.closest(`${FORM} > .what`)) takeBack(form); show(form); });

  const goOn = () => {
    if (went.form.isConnected) return; const { before, around } = went, next = before?.isConnected ? before.nextElementSibling : around.firstElementChild, to = next ?? around; went = null; there.disconnect();
    if (document.activeElement !== document.body || !to.isConnected) return; if (to.tabIndex < 0) to.tabIndex = -1; to.focus({ preventScroll: true }); to.scrollIntoView({ block: 'nearest', behavior: PIU.calm() ? 'instant' : 'smooth' });
  };
  const there = new MutationObserver(goOn);
  document.addEventListener('click', e => {
    const go = e.target.closest?.(GO), form = go?.closest(FORM); if (!form || go.matches('[aria-busy=true], [data-waits]')) return;
    if (isAgreed(form)) { went = { form, before: form.previousElementSibling, around: form.parentElement }; there.observe(document, { subtree: true, childList: true }); return; }
    e.preventDefault(); e.stopImmediatePropagation(); leadToWhatsMissing(form);
  }, true);
  PIU.afterADrop(() => setTimeout(() => all().forEach(show), AFTER_A_DROP));
})();
