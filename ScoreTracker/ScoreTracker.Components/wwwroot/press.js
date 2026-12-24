(() => {
  const STAY = 2000, shown = new Map();
  const make = (tag, given) => Object.assign(document.createElement(tag), given), over = b => b.closest('dialog') ?? document.body;
  const later = text => new ClipboardItem({ 'text/plain': text.then(words => new Blob([words], { type: 'text/plain' })) });
  const write = async (text, b) => {
    try { await (typeof text === 'string' ? navigator.clipboard.writeText(text) : navigator.clipboard.write([later(text)])); return true; } catch { }
    const box = make('textarea', { value: await text, readOnly: true, className: 'piu-hide' }), had = document.activeElement; over(b).append(box); box.select();
    const copied = document.execCommand('copy'); box.remove(); had?.focus({ preventScroll: true }); return copied;
  };

  const voice = make('div', { className: 'piu-hide' }); voice.setAttribute('role', 'status');
  const aloud = (words, b) => { voice.textContent = ''; over(b).append(voice); setTimeout(() => { voice.textContent = words; }, 60); };
  const rest = b => { const { late, marks } = shown.get(b) ?? {}; clearTimeout(late); marks?.forEach(mark => mark.remove()); shown.delete(b); b.removeAttribute('data-done'); b.style.width = ''; };
  const done = (b, words, art) => {
    rest(b); const at = b.getBoundingClientRect(), tick = art?.cloneNode(true), tip = make('div', { className: 'piu-tip', popover: 'manual', textContent: words });
    b.style.width = getComputedStyle(b).width; b.dataset.done = 'yes'; if (tick) b.append(tick); tip.dataset.said = ''; tip.setAttribute('aria-hidden', 'true'); over(b).append(tip); tip.showPopover();
    tip.style.left = `${Math.max(8, Math.min(at.left + (at.width - tip.offsetWidth) / 2, document.documentElement.clientWidth - tip.offsetWidth - 8))}px`;
    tip.style.top = `${at.top > tip.offsetHeight + 14 ? at.top - tip.offsetHeight - 7 : at.bottom + 7}px`;
    shown.set(b, { marks: [tick, tip].filter(Boolean), late: setTimeout(rest, STAY, b) }); aloud(words, b);
  };
  const copy = async (text, b, by) => { if (await write(text, b)) done(b, by.dataset.said, b === by ? null : by.querySelector('[data-tick]')); };
  const waiting = new WeakMap(), secretOf = box => new Promise(given => waiting.set(box, [...waiting.get(box) ?? [], given]));
  PIU.arrives('.piu-code > data', ({ value, parentElement: box }) => { waiting.get(box)?.forEach(given => given(value)); waiting.delete(box); });
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-copy], [data-copy-secret]'), b = by?.matches('.piu-menu > *') ? PIU.openerOf(by.parentElement) : by; if (!b || by.disabled) return;
    void copy(by.dataset.copy ?? secretOf(by.closest('.piu-code')), b, by);
  });
})();
