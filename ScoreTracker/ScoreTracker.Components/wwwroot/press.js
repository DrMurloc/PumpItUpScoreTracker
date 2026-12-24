(() => {
  const STAY = 2000, shown = new Map();
  const make = (tag, given) => Object.assign(document.createElement(tag), given), over = b => b.closest('dialog') ?? document.body;
  const write = async (text, b) => {
    try { await navigator.clipboard.writeText(text); return true; } catch { }
    const box = make('textarea', { value: text, readOnly: true, className: 'piu-hide' }), had = document.activeElement; over(b).append(box); box.select();
    const copied = document.execCommand('copy'); box.remove(); had?.focus({ preventScroll: true }); return copied;
  };

  const voice = make('div', { className: 'piu-hide' }); voice.setAttribute('role', 'status');
  const aloud = (words, b) => { voice.textContent = ''; over(b).append(voice); setTimeout(() => { voice.textContent = words; }, 60); };
  const rest = b => { const { late, marks } = shown.get(b) ?? {}; clearTimeout(late); marks?.forEach(mark => mark.remove()); shown.delete(b); b.removeAttribute('data-done'); b.style.width = ''; };
  const done = (b, words, art) => {
    rest(b); const at = b.getBoundingClientRect(), tick = art.cloneNode(true), tip = make('div', { className: 'piu-tip', popover: 'manual', textContent: words });
    b.style.width = `${at.width}px`; b.dataset.done = 'yes'; b.append(tick); tip.dataset.said = ''; tip.setAttribute('aria-hidden', 'true'); over(b).append(tip); tip.showPopover();
    tip.style.left = `${Math.max(8, Math.min(at.left + (at.width - tip.offsetWidth) / 2, document.documentElement.clientWidth - tip.offsetWidth - 8))}px`;
    tip.style.top = `${at.top > tip.offsetHeight + 14 ? at.top - tip.offsetHeight - 7 : at.bottom + 7}px`;
    shown.set(b, { marks: [tick, tip], late: setTimeout(rest, STAY, b) }); aloud(words, b);
  };
  document.addEventListener('click', async e => {
    const row = e.target.closest?.('.piu-menu > [data-copy]'), b = row && PIU.openerOf(row.parentElement); if (!b) return;
    if (await write(row.dataset.copy, b)) done(b, row.dataset.said, row.querySelector('[data-tick]'));
  });
})();
