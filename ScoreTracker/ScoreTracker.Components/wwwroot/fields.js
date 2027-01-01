(() => {
  const FIGURE = '.piu-box [data-figure]', UNTIL_IT_RUNS = 380, ONE_MORE_EVERY = 70, near = (e, what) => e.target.closest?.(what), on = (type, hear) => document.addEventListener(type, hear);
  const loose = new WeakSet(), plain = text => text.normalize('NFKC').replaceAll('\u2212', '-'), isDigit = letter => letter >= '0' && letter <= '9', digitsOf = text => [...plain(text)].filter(isDigit).join('');
  const placesIn = text => (text.split('.')[1] ?? '').length, placesOf = box => placesIn(box.dataset.by), isAFigure = (letter, { point }) => isDigit(letter) || letter === point || letter === '-';
  const figuresIn = (text, marks) => [...plain(text)].filter(letter => isAFigure(letter, marks)).join(''), textOf = box => figuresIn(box.value, box.dataset).replace(box.dataset.point, '.');
  const valueOf = box => { const text = textOf(box); return [...text].some(isDigit) ? Number(text) : null; };
  const inGroups = (whole, { group }) => {
    const first = [...whole].findIndex(digit => digit !== '0'), digits = first < 0 ? whole.slice(0, 1) : whole.slice(first), parts = [];
    for (let end = digits.length; end > 0; end -= 3) parts.push(digits.slice(Math.max(0, end - 3), end)); return parts.reverse().join(group);
  };
  const write = (sign, whole, part, marks) => sign + (inGroups(whole, marks) || '0') + (part && marks.point + part);

  const takeTheMark = (box, typed) => {
    const { point } = box.dataset, at = box.selectionStart, before = box.value.slice(0, at - 1), after = box.value.slice(at), put = (text, caret) => { box.value = text; box.setSelectionRange(caret, caret); };
    if (!(before + after).includes(point)) { if (typed === point) loose.delete(box); else loose.add(box); put(before + point + after, at); return; }
    if (after || before.split(point)[1].length !== 3) { put(before + after, at - 1); return; }
    loose.delete(box); const whole = before.replace(point, '') + point; put(whole, whole.length);
  };
  const tidy = box => {
    const marks = box.dataset, { point } = marks, text = figuresIn(box.value, marks), most = placesOf(box); let caret = figuresIn(box.value.slice(0, box.selectionStart), marks).length;
    let [whole, ...rest] = text.replaceAll('-', '').split(point), part = rest.join(''), hasPoint = most > 0 && rest.length > 0;
    if (loose.has(box) && part.length === 3 && most < 3) { whole += part; part = ''; hasPoint = false; loose.delete(box); caret--; }
    const now = (text[0] === '-' && !(marks.min >= 0) ? '-' : '') + inGroups(whole, marks) + (hasPoint ? point + part : ''); if (now === box.value) return;
    box.value = now; let at = 0, seen = 0; while (at < now.length && seen < caret) if (isAFigure(now[at++], marks)) seen++; box.setSelectionRange(at, at);
  };
  const showItsEnds = box => {
    const value = valueOf(box), { min, max } = box.dataset; if (value === null) box.removeAttribute('aria-valuenow'); else box.setAttribute('aria-valuenow', value);
    for (const by of box.closest('.piu-box').querySelectorAll('[data-nudge]')) { const isEnd = value !== null && (by.dataset.nudge < 0 ? value <= +min : value >= +max); by.toggleAttribute('data-end', isEnd); if (isEnd) by.setAttribute('aria-disabled', 'true'); else by.removeAttribute('aria-disabled'); }
    for (const pick of box.closest('.piu-field')?.querySelectorAll('[data-quick]') ?? []) pick.setAttribute('aria-pressed', String(+pick.dataset.quick === value));
  };
  const typed = (e, box) => { if (e.isComposing) return; const letter = plain(e.data ?? ''); if ((letter === '.' || letter === ',') && placesOf(box)) takeTheMark(box, letter); tidy(box); showItsEnds(box); };
  const finish = box => { const text = textOf(box), [whole, part = ''] = text.replace('-', '').split('.'), now = [...text].some(isDigit) ? write(text[0] === '-' ? '-' : '', whole, part, box.dataset) : ''; if (now !== box.value) PIU.type(box, now); };

  const put = (box, number, places, hands) => {
    const [whole, part = ''] = Math.abs(number).toFixed(places).split('.'); let end = part.length; while (part[end - 1] === '0') end--;
    hands(box, write(number < 0 ? '-' : '', whole, part.slice(0, end), box.dataset));
  };
  const nudge = (box, by, hands) => {
    const value = valueOf(box), least = +(box.dataset.min ?? -Infinity), most = +(box.dataset.max ?? Infinity), to = value === null ? Math.max(0, least) : value + by * box.dataset.by;
    put(box, Math.min(most, Math.max(least, to)), Math.max(placesOf(box), placesIn(textOf(box))), hands);
  };
  const figureBeside = by => by.closest('.piu-box').querySelector(FIGURE); let running = 0, hasRun = false, fresh = null;
  const stop = () => clearTimeout(running), run = by => { hasRun = true; if (by.disabled || by.dataset.end !== undefined || !by.isConnected) return; nudge(figureBeside(by), +by.dataset.nudge, PIU.type); running = setTimeout(run, ONE_MORE_EVERY, by); };
  on('pointerdown', e => {
    const by = near(e, '[data-nudge]'), box = near(e, FIGURE); fresh = box && document.activeElement !== box ? box : null; hasRun = false;
    if (by && !e.button) { stop(); running = setTimeout(run, UNTIL_IT_RUNS, by); }
  });
  for (const type of ['pointerup', 'pointercancel', 'blur']) addEventListener(type, stop);
  for (const type of ['mousedown', 'contextmenu']) on(type, e => { if (near(e, '[data-nudge]')) e.preventDefault(); });
  on('click', e => {
    const by = near(e, '[data-nudge]:not([data-end])'), pick = near(e, '[data-quick]'), box = near(e, FIGURE);
    if (by && !hasRun) nudge(figureBeside(by), +by.dataset.nudge, PIU.write); if (pick) put(pick.closest('.piu-field').querySelector(FIGURE), +pick.dataset.quick, placesIn(pick.dataset.quick), PIU.write);
    if (box && box === fresh && box.selectionStart === box.selectionEnd) box.select(); fresh = null; hasRun = false;
  });
  on('keydown', e => {
    const box = near(e, FIGURE), way = { ArrowUp: 1, ArrowDown: -1 }[e.key]; if (!box || e.shiftKey || e.ctrlKey || e.metaKey || e.altKey) return;
    if (way) { e.preventDefault(); nudge(box, way, PIU.type); }
    const next = box.selectionStart + 1; if (e.key === 'Delete' && box.selectionEnd === next - 1 && box.value[next - 1] === box.dataset.group) box.setSelectionRange(next, next);
  });
  on('paste', e => {
    const box = near(e, FIGURE); if (!box) return; e.preventDefault();
    const text = plain(e.clipboardData.getData('text')), { point } = box.dataset, marks = [...text].filter(letter => letter === '.' || letter === ','), at = Math.max(text.lastIndexOf('.'), text.lastIndexOf(',')), after = digitsOf(text.slice(at + 1));
    const hasDecimals = new Set(marks).size > 1 || marks.length === 1 && (after.length !== 3 || placesOf(box) > 0 && text[at] === point), sign = text.trim()[0] === '-' ? '-' : '';
    box.setRangeText(sign + digitsOf(hasDecimals ? text.slice(0, at) : text) + (hasDecimals && placesOf(box) ? point + after : ''), box.selectionStart, box.selectionEnd, 'end'); PIU.type(box, box.value);
  });
  on('compositionend', e => { const box = near(e, FIGURE); if (box) PIU.type(box, box.value); });
  PIU.figures = { typed, finish, showItsEnds };
})();
(() => {
  const FIGURE = '.piu-box [data-figure]', DAY = '.piu-box[data-date] > input', BOX = `:is(.piu-field > .piu-box[data-text] > :is(input, textarea), ${FIGURE}, ${DAY}, .piu-picker .piu-box > input[role=combobox], .piu-scorefield > .slot > .digits > input)`, TICK = '.piu-login > .keep input[type=checkbox]', PAUSE = 300, PAUSE_IN_A_SEARCH = 250, PAUSE_IN_A_LINE = 90, LINE = '.piu-searchline *', ALOUD = 900, A_LOOK = 30, MOST_A_MESSAGE_CARRIES = 16000;
  const kept = new WeakMap(), waiting = new Set(), grows = CSS.supports('field-sizing', 'content'); let isDown = false;
  const of = box => kept.get(box) ?? kept.set(box, { told: 0, at: [null] }).get(box), near = (e, what) => e.target.closest?.(what), part = (box, what) => box.closest('.piu-field')?.querySelector(what), isFigure = box => box.matches(FIGURE);
  const isDay = box => box.matches(DAY), isHalfTyped = box => box.validity.badInput, isAYearBegun = box => isDay(box) && box.value !== '' && box.value < '1000', showWhetherEmpty = box => box.toggleAttribute('data-empty', !box.value && !isHalfTyped(box));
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

  const bytesOf = letter => letter < 32 || letter > 0xd7ff && letter < 0xe000 ? 6 : letter === 34 || letter === 92 ? 2 : letter < 128 ? 1 : letter < 2048 ? 2 : letter < 65536 ? 3 : 4;
  const startOf = text => { let at = 0, bytes = 0; for (const letter of text) { bytes += bytesOf(letter.codePointAt(0)); if (bytes > MOST_A_MESSAGE_CARRIES) return text.slice(0, at); at += letter.length; } return text; };
  const isPastItsMost = (box, text) => text.length > (part(box, '.count')?.dataset.left ?? Infinity);
  const tooMany = box => { const start = startOf(box.value); return isPastItsMost(box, start) ? 0 : box.value.length - start.length; };
  const sayWriting = (box, on, byEnter = false, more = {}) => { if (!isDown) of(box).told++; say(box.closest('.piu-box'), 'writing', { on, byEnter, tooMany: tooMany(box), isHalfTyped: isHalfTyped(box), ...more }); };
  const tellTheStart = (box, start) => {
    of(box).isStart = true; Object.defineProperty(box, 'value', { value: start, configurable: true });
    try { box.dispatchEvent(new Event('change', { bubbles: true })); } finally { delete box.value; of(box).isStart = false; }
  };

  const tell = box => { clearTimeout(of(box).soon); if (isDown || isHalfTyped(box)) return; waiting.delete(box); box.dispatchEvent(new Event('change', { bubbles: true })); };
  const tellAll = () => waiting.forEach(tell);
  const type = (box, text) => { box.value = text; box.dispatchEvent(new Event('input', { bubbles: true })); };
  const write = (box, text) => { type(box, text); tell(box); };
  const isUnheard = box => waiting.has(box) || of(box).told > +box.dataset.heard;
  const begin = box => { of(box).isWriting = true; sayWriting(box, true); };
  const stop = (box, byEnter) => {
    const mine = of(box), wrote = mine.isWriting; if (isFigure(box)) PIU.figures.finish(box); if (waiting.has(box)) tell(box); if (isHalfTyped(box)) waiting.delete(box); if (isDay(box)) showWhetherEmpty(box);
    mine.isWriting = false; if (wrote || byEnter) sayWriting(box, false, byEnter);
  };
  const ACTS = 'button, a, label, select, summary, input', stopIfPressedElsewhere = e => {
    const box = document.activeElement; if (!e.isTrusted || !box?.matches(BOX) || !of(box).isWriting || !near(e, ACTS)) return; if (!box.closest('.piu-picker > .in, .piu-box').contains(e.target)) stop(box, false);
  };
  const isOnItsWay = box => waiting.has(box) && !isHalfTyped(box) || of(box).told > +box.dataset.heard;
  const tellAllIn = within => { for (const box of within.querySelectorAll(BOX)) if (of(box).isWriting) stop(box, false); tellAll(); };
  const heard = async within => { tellAllIn(within); const isWaitedFor = () => !isDown && [...within.querySelectorAll(BOX)].some(isOnItsWay); while (isWaitedFor()) await new Promise(done => setTimeout(done, A_LOOK)); return !isDown; };
  const isLoose = box => { const picker = box.closest('.piu-picker'); return picker !== null && box.value !== (picker.dataset.picked ?? ''); };
  const takeBack = within => { for (const box of within.querySelectorAll(BOX)) if (box.closest('[data-error=itself]') || isLoose(box)) { waiting.delete(box); clearTimeout(of(box).soon); sayWriting(box, false, false, { isTakenBack: true }); } };
  const noteWhere = box => { of(box).at = [box.selectionStart, box.selectionEnd]; };

  on('input', (e, box) => {
    if (!box) return; if (isFigure(box)) PIU.figures.typed(e, box); if (isDay(box)) showWhetherEmpty(box); const mine = of(box), begins = document.activeElement === box && !mine.isWriting; mine.text = box.value; noteWhere(box);
    if (begins) begin(box); clearTimeout(mine.soon); waiting.add(box); if (!isAYearBegun(box)) mine.soon = setTimeout(tell, box.matches('[role=combobox]') ? PAUSE_IN_A_SEARCH : box.matches(LINE) ? PAUSE_IN_A_LINE : PAUSE, box); count(box); grow(box);
  }, true);
  on('change', (e, box) => {
    if (!box) return; if (e.isTrusted && isDay(box) && waiting.has(box)) { e.stopImmediatePropagation(); return; } const mine = of(box); if (mine.isStart) { mine.told++; return; }
    clearTimeout(mine.soon); waiting.delete(box); mine.text = box.value; const start = startOf(mine.text); if (start === mine.text) { mine.told++; return; }
    e.stopImmediatePropagation(); if (isPastItsMost(box, start)) tellTheStart(box, start); else sayWriting(box, !!mine.isWriting);
  }, true);
  on('selectionchange', () => { const box = document.activeElement; if (box?.matches(BOX)) noteWhere(box); });
  on('focusout', (e, box) => { if (box) stop(box, false); });
  on('click', e => { stopIfPressedElsewhere(e); tellAll(); }, true);

  const settle = box => {
    const { text, at } = of(box); if (!isUnheard(box)) { reveal(box, false); if (isHalfTyped(box)) { box.value = ''; showWhetherEmpty(box); } return; } if (box.value === text) return;
    box.value = text; count(box); grow(box); if (isFigure(box)) PIU.figures.showItsEnds(box); if (document.activeElement === box && at[0] !== null) box.setSelectionRange(...at);
  };
  new MutationObserver(all => all.forEach(({ target }) => settle(target))).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-put'] });

  const again = box => {
    const mine = of(box); if (mine.text === undefined) return;
    mine.told = +box.dataset.heard; if (mine.isWriting) sayWriting(box, true); tell(box); if (!mine.isWriting) sayWriting(box, false);
  };
  on('components-reconnect-state-changed', e => { isDown = e.detail.state !== 'hide'; if (!isDown) setTimeout(() => document.querySelectorAll(`${BOX}[data-heard]`).forEach(again), PAUSE); }, true);

  on('keydown', (e, box) => { if (box && isDay(box) && !of(box).isWriting && !e.ctrlKey && !e.metaKey && (e.key.length === 1 && e.key !== ' ' || ['Backspace', 'Delete', 'ArrowUp', 'ArrowDown'].includes(e.key))) begin(box); });
  on('keyup', (e, box) => { if (box && isDay(box)) showWhetherEmpty(box); });
  on('keydown', (e, box) => {
    if (!box || box.matches('textarea') || e.defaultPrevented || e.keyCode === 229) return;
    if (e.key === 'Escape' && box.type === 'search' && box.value) { e.preventDefault(); write(box, ''); }
    if (e.key !== 'Enter') return; if (box.matches(LINE)) { e.preventDefault(); box.blur(); return; } const both = [...box.closest('.piu-login')?.querySelectorAll(BOX) ?? []], next = both[both.indexOf(box) + 1];
    if (!next && box.dataset.enter === undefined && !PIU.isSavedByEnter?.(box)) return; e.preventDefault(); if (e.repeat) return;
    if (next) next.focus(); else { tellAll(); stop(box, true); }
  });
  on('click', e => {
    const room = near(e, '.piu-box'), box = room?.querySelector(BOX); if (!box) return;
    if (near(e, '[data-clear]')) { box.focus(); write(box, ''); } else if (near(e, '[data-reveal]')) reveal(box, box.type === 'password'); else if (!near(e, 'button, input, textarea')) box.focus();
  });
  on('click', e => { const tick = near(e, TICK); if (!tick?.checked) return; e.preventDefault(); say(tick, 'tickasked', { on: true }); });
  PIU.arrives(BOX, grow);
  const tellNow = box => { if (waiting.has(box)) tell(box); };
  const pickedIn = (box, text) => { const mine = of(box); clearTimeout(mine.soon); waiting.delete(box); Object.assign(mine, { text, isWriting: false }); box.value = text; };
  const putThePickBack = (box, was) => { const [pick] = was.split(' ', 1); pickedIn(box, was.slice(pick.length + 1)); box.closest('.piu-picker').dataset.pick = pick; sayWriting(box, false, false, { isTakenBack: true, pick: +pick }); };
  const thatIsAll = box => sayWriting(box, !!of(box).isWriting, false, { thatIsAll: true });
  Object.assign(PIU, { type, write, thatIsAll, tellNow, pickedIn, tellAllIn, heard, takeBack, putThePickBack });
})();
