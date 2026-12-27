(() => {
  const BOX = ':is(.piu-field > .piu-box[data-text], .piu-scorefield > .slot > .digits) > :is(input, textarea)', TICK = '.piu-login > .keep input[type=checkbox]', PAUSE = 300, ALOUD = 900;
  const kept = new WeakMap(), waiting = new Set(), grows = CSS.supports('field-sizing', 'content'); let isDown = false;
  const of = box => kept.get(box) ?? kept.set(box, { told: 0, at: [null] }).get(box), near = (e, what) => e.target.closest?.(what), part = (box, what) => box.closest('.piu-field').querySelector(what);
  const on = (type, hear, first = false) => document.addEventListener(type, e => hear(e, e.target.matches?.(BOX) ? e.target : null), first);
  const say = (from, name, detail) => { if (!isDown) from.dispatchEvent(new CustomEvent(name, { bubbles: true, detail })); };

  const grow = box => { if (grows || !box.matches('textarea')) return; box.style.height = 'auto'; box.style.height = `${box.scrollHeight}px`; };
  const count = box => {
    const says = part(box, '.count'), mine = of(box); if (!says) return;
    const most = +says.dataset.left, left = most - box.value.length, words = says.dataset.words.split('|')[+(left < 0)];
    says.hidden = left > Math.min(50, most / 5); says.toggleAttribute('data-over', left < 0); says.firstChild.nodeValue = words.replace('{0}', Math.abs(left).toLocaleString(box.closest('[lang]')?.lang || 'en'));
    clearTimeout(mine.aloud); mine.aloud = setTimeout(() => { part(box, '[data-aloud]').textContent = says.hidden ? '' : says.textContent; }, ALOUD);
  };
  const reveal = (box, shows) => {
    const eye = box.parentElement.querySelector('[data-reveal]'); if (!eye || shows === (box.type === 'text')) return;
    box.type = shows ? 'text' : 'password'; eye.setAttribute('aria-label', shows ? eye.dataset.hide : eye.dataset.show); eye.querySelectorAll('svg').forEach(art => art.toggleAttribute('hidden'));
  };

  const tell = box => { clearTimeout(of(box).soon); if (isDown) return; waiting.delete(box); box.dispatchEvent(new Event('change', { bubbles: true })); };
  const tellAll = () => waiting.forEach(tell);
  const write = (box, text) => { box.value = text; box.dispatchEvent(new Event('input', { bubbles: true })); tell(box); };
  const isUnheard = box => waiting.has(box) || of(box).told > +box.dataset.heard;
  const stop = (box, byEnter) => {
    const mine = of(box), wrote = mine.isWriting; if (waiting.has(box)) tell(box);
    mine.isWriting = false; if (wrote || byEnter) say(box, 'writing', { on: false, byEnter });
  };
  const noteWhere = box => { of(box).at = [box.selectionStart, box.selectionEnd]; };

  on('input', (e, box) => {
    if (!box) return; const mine = of(box), begins = document.activeElement === box && !mine.isWriting; mine.text = box.value; noteWhere(box);
    if (begins) { mine.isWriting = true; say(box, 'writing', { on: true, byEnter: false }); }
    clearTimeout(mine.soon); waiting.add(box); mine.soon = setTimeout(tell, PAUSE, box); count(box); grow(box);
  }, true);
  on('change', (e, box) => { if (!box) return; const mine = of(box); clearTimeout(mine.soon); waiting.delete(box); mine.text = box.value; mine.told++; }, true);
  on('selectionchange', () => { const box = document.activeElement; if (box?.matches(BOX)) noteWhere(box); });
  on('focusout', (e, box) => { if (box) stop(box, false); });
  on('click', tellAll, true);

  const settle = box => {
    const { text, at } = of(box); if (!isUnheard(box)) { reveal(box, false); return; } if (box.value === text) return;
    box.value = text; count(box); grow(box); if (document.activeElement === box && at[0] !== null) box.setSelectionRange(...at);
  };
  new MutationObserver(all => all.forEach(({ target }) => settle(target))).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-put'] });

  const again = box => {
    const mine = of(box); if (mine.text === undefined) return;
    mine.told = +box.dataset.heard; if (mine.isWriting) say(box, 'writing', { on: true, byEnter: false }); tell(box); if (!mine.isWriting) say(box, 'writing', { on: false, byEnter: false });
  };
  on('components-reconnect-state-changed', e => { isDown = e.detail.state !== 'hide'; if (!isDown) setTimeout(() => document.querySelectorAll(`${BOX}[data-heard]`).forEach(again), PAUSE); }, true);

  on('keydown', (e, box) => {
    if (!box || box.matches('textarea') || e.defaultPrevented || e.keyCode === 229) return;
    if (e.key === 'Escape' && box.type === 'search' && box.value) { e.preventDefault(); write(box, ''); }
    if (e.key !== 'Enter') return; const both = [...box.closest('.piu-login')?.querySelectorAll(BOX) ?? []], next = both[both.indexOf(box) + 1];
    if (!next && box.dataset.enter === undefined) return; e.preventDefault(); if (e.repeat) return;
    if (next) next.focus(); else { tellAll(); stop(box, true); }
  });
  on('click', e => {
    const room = near(e, '.piu-box'), box = room?.querySelector(':scope > :is(input, textarea), :scope > .digits > input'); if (!box) return;
    if (near(e, '[data-clear]')) { box.focus(); write(box, ''); } else if (near(e, '[data-reveal]')) reveal(box, box.type === 'password'); else if (!near(e, 'button, input, textarea')) box.focus();
  });
  on('click', e => { const tick = near(e, TICK); if (!tick?.checked) return; e.preventDefault(); say(tick, 'tickasked', { on: true }); });
  PIU.arrives(BOX, grow);
  PIU.thatIsAll = box => say(box, 'writing', { on: false, byEnter: false, thatIsAll: true });
})();
