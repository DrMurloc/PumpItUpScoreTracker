(() => {
  const FIELD = '.piu-filterfield', LETTERS = `${FIELD} .f-letters > textarea`, ROW = '.f-row', PAUSE = 30, WISHES = { fits: 0, next: 1, list: 2, run: 3 }, MOST_IT_SENDS = 4000;
  const root = document.documentElement, isAFinger = () => matchMedia('(pointer: coarse)').matches, layers = () => isAFinger() && matchMedia('(max-width: 899.98px)').matches;
  const $ = (what, within) => within.querySelector(what), all = (what, within) => [...within.querySelectorAll(what)], sizeOf = el => el.getBoundingClientRect(), fieldAt = el => el?.closest?.(FIELD) ?? null, every = () => all(FIELD, document).filter(field => states.has(field));
  const states = new WeakMap(), of = field => states.get(field), boxOf = field => $('.f-letters > textarea', field), frameOf = field => $(':scope > .frame', field), textOf = field => boxOf(field).value;
  const listOf = field => $('.f-list:not([data-late])', field), panelOf = field => $('.f-fields:not([data-shut])', field), rowsIn = field => all(`.f-rows ${ROW}`, listOf(field) ?? document.createElement('i')), isAsleep = field => field.dataset.live === undefined || field.closest('[data-offline]') !== null && !field.closest('[data-local]');
  const placeOfTheCaret = field => { const { isIn, caret } = of(field); return isIn ? caret ?? textOf(field).length : null; };

  const send = (field, says) => { if (isAsleep(field)) return; field.dispatchEvent(new CustomEvent('filterasked', { bubbles: true, detail: { put: of(field).put, finger: isAFinger(), ...says } })); };
  const ask = (field, how = {}) => {
    if (field.dataset.live === undefined) return; const s = of(field), text = textOf(field), { wish = s.next ? 'next' : 'fits', before = null, isFresh = false, leaves = false, isLaid = s.isLaid, mended = null, fields = null } = how, caret = leaves ? null : placeOfTheCaret(field), isWhole = text.length <= MOST_IT_SENDS;
    clearTimeout(s.soon); s.soon = 0; leaveBehind(field); s.number++; s.asked = text; s.how = { wish, leaves, isLaid };
    send(field, { number: s.number, text: text.slice(0, MOST_IT_SENDS), caret, before: isWhole && before?.length <= MOST_IT_SENDS ? before : null, from: s.pressed?.from, to: s.pressed?.to, wish: WISHES[wish], keeps: !isFresh && isListed(field), leaves, isLaid, mended, fields: fields ?? ($('.f-fields[data-shut]', field) ? false : null) });
  };
  const soon = (field, how) => { const s = of(field); clearTimeout(s.soon); s.later = how; s.soon = setTimeout(ask, PAUSE, field, how); };
  const whenRight = (field, act) => { const s = of(field); if (s.soon) ask(field, s.later); if (s.isRight) act(); else s.waits.push(act); };
  const goOn = field => { const s = of(field); while (s.isRight && s.waits.length) s.waits.shift()(); };

  const DRAWN = '.f-count, .f-tell, .f-list, [data-does=run] > .label', drawnIn = field => all(DRAWN, field).filter(part => part.dataset.was === undefined);
  const copyOf = part => { const copy = part.cloneNode(true); for (const each of [copy, ...all('[id]', copy)]) each.removeAttribute('id'); copy.dataset.was = ''; copy.setAttribute('aria-hidden', 'true'); return copy; };
  const leaveBehind = field => { const s = of(field); if (!s.isRight) return; s.isRight = false; s.was = drawnIn(field).map(part => [part.parentElement, copyOf(part)]); };
  const uncover = field => { all('[data-was]', field).forEach(copy => copy.remove()); all('[data-late]', field).forEach(part => part.removeAttribute('data-late')); };
  const cover = field => { const s = of(field); uncover(field); for (const part of drawnIn(field)) part.dataset.late = ''; for (const [place, copy] of s.was) place.append(copy); const rows = $('.f-list[data-was] > .f-rows', field); if (rows) rows.scrollTop = s.y; };

  const changeOf = (was, to) => {
    const least = Math.min(was.length, to.length); let from = 0, same = 0; while (from < least && was[from] === to[from]) from++; while (same < least - from && was.at(-1 - same) === to.at(-1 - same)) same++;
    return { from, cut: was.length - from - same, letters: to.slice(from, to.length - same) };
  };
  const isSpace = letter => letter === undefined || /\s/.test(letter);
  const recolor = field => {
    const s = of(field), { was, text } = { was: s.shown, text: textOf(field) }; if (was === text) return; s.shown = text; const { from, cut, letters } = changeOf(was, text), ink = !isSpace(was[from - 1]) ? s.inks[from - 1] : !isSpace(was[from + cut]) ? s.inks[from + cut] : 'w', moved = place => place <= from ? place : Math.max(from, place - cut) + letters.length;
    s.inks = s.inks.slice(0, from) + ink.repeat(letters.length) + s.inks.slice(from + cut); s.wrong = s.wrong.map(ends => ends.map(moved)).filter(([a, z]) => a < z); s.ahead = '';
  };
  const MOST_STOPS = 100, MOST_LETTERS = 1000;
  const stopAt = (field, text, caret) => { const { stops } = of(field); stops.delete(text); stops.set(text, caret); if (stops.size > MOST_STOPS) stops.delete(stops.keys().next().value); };
  const goToAStop = (field, way) => { const box = boxOf(field), { stops } = of(field); for (let left = MOST_LETTERS; left && !stops.has(box.value) && document.queryCommandEnabled(way); left--) document.execCommand(way); const caret = stops.get(box.value); if (caret !== undefined) box.setSelectionRange(caret, caret); };
  const write = (field, { from, cut, letters }, caret) => {
    const s = of(field), box = boxOf(field), was = box.value, to = was.slice(0, from) + letters + was.slice(from + cut); s.isWriting = true; if (to !== was) stopAt(field, was, s.caret ?? was.length);
    if (to !== was && s.isIn) {
      if (document.activeElement !== box) box.focus({ preventScroll: true }); box.setSelectionRange(from, from + cut);
      if (letters) document.execCommand('insertText', false, letters); else document.execCommand('delete');
    }
    if (box.value !== to) box.value = to; recolor(field); stopAt(field, to, caret);
    if (s.isIn && document.activeElement === box) box.setSelectionRange(caret, caret); s.caret = caret; s.isWriting = false;
  };

  const INKS = { w: 'words', _: 'space', f: 'field', g: 'sign', v: 'value', l: 'level', s: 'level', d: 'level', c: 'level', j: 'joiner', b: 'bracket', u: 'unknown' }, SIDES = { s: 's', d: 'd', c: 'coop' };
  const lettersIn = (letters, marks) => { const span = document.createElement('span'); span.textContent = letters; Object.assign(span.dataset, marks); return span; };
  const ink = field => {
    const s = of(field), text = textOf(field), spans = [], cuts = [...s.wrong.flat(), ...s.pressed ? [s.pressed.from, s.pressed.to] : []], isIn = ends => (a, z) => ends[0] <= a && z <= ends[1];
    for (let from = 0, to = 0; from < text.length; from = to) {
      const code = s.inks[from]; to = from + 1; while (to < text.length && s.inks[to] === code && code !== 'b') to++;
      const ends = [from, ...cuts.filter(cut => cut > from && cut < to).sort((a, b) => a - b), to];
      ends.slice(1).forEach((z, at) => {
        const a = ends[at]; if (a === z) return; const marks = { ink: INKS[code], from, to }; if (SIDES[code]) marks.side = SIDES[code];
        if (s.wrong.some(each => isIn(each)(a, z))) marks.wrong = ''; if (s.pressed && s.pressed.from < s.pressed.to && isIn([s.pressed.from, s.pressed.to])(a, z)) marks.pressed = ''; spans.push(lettersIn(text.slice(a, z), marks));
      });
    }
    if (s.ahead && isInIt(field)) spans.push(Object.assign(lettersIn(s.ahead, {}), { className: 'f-ahead' })); $('.f-ink', field).replaceChildren(...spans, '\u200b');
  };

  const isInIt = field => of(field).isIn || field.dataset.held !== undefined, isListed = field => field.dataset.listed !== undefined;
  const lookAtAll = (fields, ...all) => { for (const put of fields.flatMap(field => all.map(see => see(field)))) put?.(); }; let arrived = null;
  const look = (field, ...all) => { if (arrived) arrived.add(field); else lookAtAll([field], ...all); };
  const LINES_AT_REST = 3;
  const fold = field => {
    const says = $('.f-folded', field); if (isInIt(field)) return () => { says.hidden = true; field.removeAttribute('data-long'); };
    const { paddingTop, lineHeight } = getComputedStyle(boxOf(field)), more = Math.round(($('.f-letters', field).scrollHeight - 2 * parseFloat(paddingTop)) / (parseFloat(lineHeight) || 24)) - LINES_AT_REST;
    return () => { says.hidden = more < 1; says.textContent = (more === 1 ? says.dataset.one : says.dataset.many).replace('{0}', more); field.toggleAttribute('data-long', more > 0); };
  };
  const placeOf = (field, letter) => {
    const letters = $('.f-ink', field), walk = document.createTreeWalker(letters, NodeFilter.SHOW_TEXT, node => node.parentElement.matches('.f-ahead') ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT), range = document.createRange(); let at = 0;
    while (walk.nextNode()) { const { currentNode: node } = walk, { length } = node.data; if (letter < at + length) { range.setStart(node, letter - at); range.setEnd(node, letter - at + 1); return range.getClientRects()[0] ?? sizeOf(node.parentElement); } at += length; }
    const { left, top } = sizeOf(letters); return { left: left + 16, right: left + 16, top: top + 12, bottom: top + 36 };
  };
  const NEAR_THE_EDGE = 12;
  const follow = field => {
    const pane = $('.f-scroll', field); if (!isInIt(field) || pane.scrollHeight <= pane.clientHeight + 1) return null; const at = placeOf(field, Math.max(0, (placeOfTheCaret(field) ?? textOf(field).length) - 1)), seen = sizeOf(pane);
    const by = at.top < seen.top + NEAR_THE_EDGE ? at.top - seen.top - NEAR_THE_EDGE : at.bottom > seen.bottom - NEAR_THE_EDGE ? at.bottom - seen.bottom + NEAR_THE_EDGE : 0; return by ? () => { pane.scrollTop += by; } : null;
  };
  const LEAST_ROOM = 220, LEAST_FOR_ALL = 320, TO_THE_EDGE = 14, BESIDE_THE_WORD = 19;
  const hang = field => {
    const list = listOf(field), panel = panelOf(field), { isLaid, pressed } = of(field), isHung = box => box !== null && !isLaid && getComputedStyle(box).position === 'absolute', room = (box, least) => Math.round(Math.max(least, innerHeight - sizeOf(box).top - TO_THE_EDGE));
    const isHeld = field.dataset.held !== undefined, tall = isHung(panel) && !isHeld ? room(panel, LEAST_FOR_ALL) : 0; if (!isListed(field) || !isHung(list)) return () => { panel?.style.setProperty('height', tall ? `${tall}px` : ''); list?.style.removeProperty('max-height'); };
    const { x: stood } = of(field), text = textOf(field), before = text.slice(0, placeOfTheCaret(field) ?? text.length) + (of(field).next && !isSpace(text.at(-1)) ? ' ' : ''), from = pressed && pressed.from < pressed.to ? pressed.from : before.length - /\S*$/.exec(before)[0].length, frame = sizeOf(frameOf(field));
    const x = from < text.length ? placeOf(field, from).left : from ? placeOf(field, Math.min(from, text.length) - 1).right : placeOf(field, 0).left, left = Math.round(Math.max(0, Math.min(x - frame.left - BESIDE_THE_WORD, frame.width - list.offsetWidth))), high = room(list, LEAST_ROOM), at = of(field).isSame && stood !== undefined ? stood : left;
    return () => { of(field).x = at; list.style.setProperty('--at', `${at}px`); list.style.maxHeight = isHeld ? '' : `${high}px`; };
  };

  const light = (field, id, isAsked) => {
    const rows = rowsIn(field), on = id === null ? null : rows.find(row => row.dataset.id === id) ?? null, box = boxOf(field); of(field).lit = on ? id : null;
    for (const row of rows) { const is = String(row === on); if (row.getAttribute('aria-selected') !== is) row.setAttribute('aria-selected', is); }
    if (on?.id) box.setAttribute('aria-activedescendant', on.id); else box.removeAttribute('aria-activedescendant'); if (isAsked && on) { into(field, on); peek(field, id); }
  };
  const litIn = field => { const { lit } = of(field); return isListed(field) && lit !== null ? rowsIn(field).find(row => row.dataset.id === lit) ?? null : null; };
  const into = (field, row, isInTheMiddle) => {
    const pane = row.closest('.f-rows'), at = sizeOf(row), seen = sizeOf(pane), out = at.top < seen.top + 4 ? at.top - seen.top - 28 : at.bottom > seen.bottom - 4 ? at.bottom - seen.bottom + 12 : 0; if (!out) return;
    pane.scrollTop += isInTheMiddle ? at.top - seen.top - (seen.height - at.height) / 2 : out; of(field).y = pane.scrollTop;
  };
  const seat = field => {
    const s = of(field), pane = isListed(field) ? $('.f-rows', listOf(field)) : null, { isSame } = s; if (!pane) return; if (!isSame) s.y = 0;
    if (pane.scrollTop !== s.y) pane.scrollTop = s.y; const lit = litIn(field), ticked = isSame ? null : $(`${ROW}[data-on]`, pane); if (lit && lit !== $(ROW, pane)) into(field, lit); else if (!lit && ticked) into(field, ticked, true);
  };
  const peek = (field, id = '') => { const s = of(field); clearTimeout(s.rests); if (field.dataset.looks === undefined || s.looks === id) return; s.looks = id; send(field, { looks: id }); };

  const A_PAUSE = 600;
  const tellWhatIsWrong = field => {
    const s = of(field), wrong = $('.f-tell:not([data-late]) > .f-wrong', field), what = wrong && `${s.wrong} ${wrong.textContent}`, tell = () => { s.told = what; field.dataset.told = ''; look(field, hang); }; clearTimeout(s.telling);
    if (!wrong) { s.told = null; field.removeAttribute('data-told'); return; } if (!s.isIn || s.isAsked || s.told === what) { tell(); return; } field.removeAttribute('data-told'); s.telling = setTimeout(tell, A_PAUSE);
  };
  const draw = (field, lit = null) => {
    const s = of(field), isIn = isInIt(field), box = boxOf(field), list = listOf(field), isOpen = isIn && (!s.isShut || field.dataset.held !== undefined) && list !== null; field.toggleAttribute('data-in', isIn); field.toggleAttribute('data-empty', !box.value); field.toggleAttribute('data-listed', isOpen); field.dataset.inked = '';
    box.setAttribute('aria-expanded', String(isOpen && $(ROW, list) !== null)); ink(field); light(field, isOpen ? lit : null); const ids = isOpen ? rowsIn(field).map(row => row.dataset.id).join('\n') : null; s.isSame = ids !== null && ids === s.ids && (s.isSame || !arrived?.has(field)); s.ids = ids; const canGoBack = s.isIn && document.queryCommandEnabled('undo'); for (const by of all('.piu-iconbtn[data-does=undo]', field)) by.disabled = !canGoBack;
    look(field, fold, follow, hang); if (!arrived) seat(field);
  };
  const together = () => { if (arrived) return; arrived = new Set(); queueMicrotask(() => { const fields = [...arrived]; arrived = null; lookAtAll(fields, fold, follow, hang); fields.forEach(seat); }); };

  const takeThePut = (field, number, text) => {
    const s = of(field), box = boxOf(field), was = box.value; leaveBehind(field); clearTimeout(s.soon); Object.assign(s, { put: number, number: 0, asked: text, before: text, soon: 0, waits: [], pressed: null, isAsked: false });
    if (was !== text) write(field, changeOf(was, text), text.length); draw(field);
  };
  const accept = (field, answer) => {
    const s = of(field), { wish } = s.how, isRun = wish === 'run'; uncover(field); s.isRight = true;
    if (answer.letters !== undefined) write(field, answer, answer.caret); else if (answer.caret !== undefined && s.isIn) write(field, { from: 0, cut: 0, letters: '' }, answer.caret);
    const text = textOf(field); s.asked = text; if (!s.isComposing) s.before = text; s.at = answer.at; s.ahead = answer.ahead; s.wrong = answer.wrong; if (isRun && !answer.ran) { s.isShut = s.next = false; s.isAsked = true; }
    s.inks = answer.inks.split(' ').filter(Boolean).map(run => run[0].repeat(+run.slice(1))).join('').padEnd(text.length, 'w').slice(0, text.length);
    if (answer.goesOn) { s.isAsked = true; goOnAt(field, answer.caret ?? text.length); } if (answer.ran) { s.pressed = null; if (s.isLaid) { s.isIn = false; lay(field, false); } else s.isShut = true; } peek(field); draw(field, answer.lit); tellWhatIsWrong(field); goOn(field);
  };
  const hear = field => {
    const s = of(field), { puts, stands, answer } = field.dataset, now = answer === undefined ? null : JSON.parse(answer); if (+puts !== s.put) takeThePut(field, +puts, stands); if (now === null || now.answer === s.answer) return; s.answer = now.answer;
    const isAbout = now.put === s.put && now.number === s.number && textOf(field) === s.asked && !s.soon, isInTheWay = s.isComposing && now.letters !== undefined && s.how.wish !== 'run'; if (isAbout && !isInTheWay) accept(field, now); else cover(field);
  };
  const wide = new ResizeObserver(() => requestAnimationFrame(() => { const changed = every().filter(field => field.clientWidth !== of(field).wide); for (const field of changed) of(field).wide = field.clientWidth; lookAtAll(changed, fold, follow, hang); }));
  PIU.arrives(FIELD, field => {
    const text = textOf(field); together();
    states.set(field, { put: +field.dataset.puts, number: 0, answer: 0, asked: text, before: text, shown: text, caret: null, inks: 'w'.repeat(text.length), wrong: [], ahead: '', at: 0, was: [], waits: [], how: { wish: 'fits' }, isRight: false, isIn: false, isLaid: false, lit: null, looks: '', y: 0, ids: null, pressed: null, soon: 0, stops: new Map([[text, text.length]]) });
    new MutationObserver(() => hear(field)).observe(field, { attributes: true, attributeFilter: ['data-puts', 'data-answer'] }); hear(field); wide.observe(field); if (field.dataset.held === 'laid') field.dataset.laid = ''; draw(field, field.dataset.held === undefined ? null : JSON.parse(field.dataset.answer).lit);
    if (field.dataset.starts !== undefined) setTimeout(() => { if (layers()) { if (document.activeElement === boxOf(field)) open(field); } else if (!isAFinger() && !document.activeElement?.matches(':focus-visible')) { goOnAt(field, textOf(field).length); ask(field, { wish: 'list' }); } });
  });
  const askedForItsFields = e => { const by = e.target.closest?.('[data-fields-of]'), field = by && document.getElementById(by.dataset.fieldsOf); return field && states.has(field) ? field : null; };
  document.addEventListener('mousedown', e => { const field = askedForItsFields(e); if (field && document.activeElement === boxOf(field)) e.preventDefault(); });
  document.addEventListener('click', e => {
    const field = askedForItsFields(e); if (!field || isAsleep(field) || panelOf(field)) return;
    if (layers() && !of(field).isLaid) open(field); whenRight(field, () => ask(field, { fields: true }));
  });

  const changeOn = (field, by) => { const [at, cut, beyond] = by.dataset.takes.split(' ').map(Number), from = of(field).at + at, letters = by.dataset.writes; return [{ from, cut, letters }, from + letters.length + beyond]; };
  const take = (field, row) => {
    const s = of(field), wasPressed = s.pressed !== null, { opens, takes, then } = row.dataset, isInThePanel = row.closest('.f-fields') !== null, isDone = then === 'is-done'; if (opens !== undefined) { if (opens) document.getElementById(opens.slice(1))?.showModal(); else ask(field, { fields: true }); return; } if (takes === undefined) return;
    leaveBehind(field); s.isIn = true; write(field, ...changeOn(field, row)); s.next = isDone && (isInThePanel || wasPressed && s.isLaid); if (s.next) toTheEnd(field); s.pressed = then === 'stays' ? { from: s.caret, to: s.caret } : null; s.isShut = isDone && wasPressed && !s.isLaid;
    ask(field, isInThePanel ? { fields: false, isFresh: true } : {}); if (isInThePanel) shutThePanel(field); draw(field, s.lit);
  };
  const mend = (field, by) => {
    const s = of(field), wasIn = s.isIn, staysOut = !wasIn && layers(); leaveBehind(field); Object.assign(s, { isIn: true, isShut: false, next: true, pressed: null }); write(field, ...changeOn(field, by)); if (staysOut) goOut(field); ask(field, { mended: +by.dataset.mend, leaves: staysOut, isLaid: s.isLaid }); draw(field);
  };
  const goOut = field => { of(field).isIn = false; boxOf(field).blur(); };
  const toTheEnd = field => { const s = of(field), box = boxOf(field); s.caret = box.value.length; if (document.activeElement === box) box.setSelectionRange(s.caret, s.caret); };
  const goOnAt = (field, caret) => { const s = of(field), box = boxOf(field); s.isIn = true; s.isShut = s.next = false; if (layers() && !s.isLaid) lay(field, true); box.focus({ preventScroll: true }); s.caret = caret; box.setSelectionRange(caret, caret); };
  const run = field => { of(field).pressed = null; ask(field, { wish: 'run' }); };
  const enter = field => whenRight(field, () => { const row = litIn(field); if (row) take(field, row); else run(field); });
  const step = field => {
    const s = of(field), box = boxOf(field), wasIn = s.isIn; leaveBehind(field); s.isIn = true; box.focus({ preventScroll: true }); s.isWriting = true; stopAt(field, box.value, s.caret ?? box.value.length); document.execCommand('undo'); goToAStop(field, 'undo'); s.isWriting = false; recolor(field);
    Object.assign(s, { caret: box.selectionStart, pressed: null, waits: [], isAsked: false, next: false, isShut: false }); if (!wasIn && layers()) { goOut(field); leave(field); } else { ask(field); draw(field); }
  };
  const clear = field => { const s = of(field), wasIn = s.isIn, text = textOf(field); leaveBehind(field); s.isIn = true; Object.assign(s, { pressed: null, waits: [], next: false, isShut: false, isAsked: false }); write(field, { from: 0, cut: text.length, letters: '' }, 0); if (wasIn) { ask(field, { isFresh: true }); draw(field); } else { goOut(field); leave(field); } };
  const leave = (field, isLaid = false) => { const s = of(field); Object.assign(s, { isIn: false, isShut: false, next: false, pressed: null, waits: [] }); peek(field); ask(field, { leaves: true, isLaid, fields: panelOf(field) ? false : null }); shutThePanel(field); draw(field); };

  const COVERS = { popover: 'manual', role: 'dialog', 'aria-modal': 'true' }, laid = () => every().filter(field => of(field).isLaid);
  const KEYBOARD = 120, isZoomed = () => visualViewport.scale > 1.02;
  const fit = field => {
    const frame = frameOf(field), seen = window.visualViewport; if (!seen || isZoomed()) return; frame.style.setProperty('--layer-top', `${Math.round(seen.offsetTop)}px`); frame.style.setProperty('--layer-tall', `${Math.round(seen.height)}px`); frame.toggleAttribute('data-keys', innerHeight - seen.height > KEYBOARD);
  };
  const lay = (field, on) => {
    const s = of(field), frame = frameOf(field); if (s.isLaid === on) return; s.isLaid = on;
    if (on) {
      field.style.height = `${field.offsetHeight}px`; field.dataset.laid = ''; for (const [name, value] of Object.entries(COVERS)) frame.setAttribute(name, value); frame.setAttribute('aria-label', boxOf(field).getAttribute('aria-label')); frame.showPopover(); root.dataset.filtering = ''; fit(field);
      for (const part of frame.children) if (!part.matches('.f-field')) PIU.cameUp(part); PIU.lies(frame, () => back(field)); return;
    }
    frame.hidePopover(); for (const name of [...Object.keys(COVERS), 'aria-label', 'data-keys']) frame.removeAttribute(name); field.removeAttribute('data-laid'); field.removeAttribute('data-wordy'); field.style.height = ''; if (!laid().length) delete root.dataset.filtering; if (!s.isIn) boxOf(field).blur(); PIU.liesNoMore(frame);
  };
  const back = field => { const s = of(field); s.isIn = false; lay(field, false); leave(field, true); };
  const open = field => { const s = of(field), box = boxOf(field); Object.assign(s, { isIn: true, isShut: false, next: true, pressed: null }); lay(field, true); box.focus({ preventScroll: true }); toTheEnd(field); ask(field, { isFresh: true }); draw(field); };

  const shutThePanel = field => { const panel = panelOf(field); if (!panel) return; panel.dataset.shut = ''; field.removeAttribute('data-paged'); PIU.liesNoMore(panel); };
  const toTheList = field => { const s = of(field), box = boxOf(field); if (!panelOf(field)) return; shutThePanel(field); s.isIn = true; s.isShut = false; s.next = (s.caret ?? box.value.length) === box.value.length; box.focus({ preventScroll: true }); box.setSelectionRange(s.caret, s.caret); ask(field, { fields: false, isFresh: true, wish: s.next ? 'next' : 'list' }); };
  PIU.arrives(`${FIELD} .f-fields`, panel => { const field = fieldAt(panel); if (!states.has(field) || field.dataset.held !== undefined) return; field.dataset.paged = ''; PIU.lies(panel, () => toTheList(field)); PIU.cameUp(panel); look(field, hang); if (!isAFinger()) $('input', panel).focus({ preventScroll: true }); });
  PIU.arrives(`${FIELD} .f-list:not([data-was])`, list => { if (states.get(fieldAt(list))?.isLaid) PIU.cameUp(list); });
  PIU.arrives(`${FIELD} .f-inside`, inside => {
    const one = inside.closest('.f-fact'), pane = one.closest('.f-all'), at = sizeOf(one), seen = sizeOf(pane), OVER = 36; if (at.top < seen.top + OVER || at.height > seen.height - OVER) pane.scrollTop += at.top - seen.top - OVER; else if (at.bottom > seen.bottom - 8) pane.scrollTop += at.bottom - seen.bottom + 8;
  });

  const typed = e => { const field = e.target.matches?.(LETTERS) ? fieldAt(e.target) : null; return field && states.has(field) ? field : null; };
  document.addEventListener('input', e => {
    const field = typed(e), s = field && of(field); if (!field || s.isWriting) return; const way = { historyUndo: 'undo', historyRedo: 'redo' }[e.inputType]; leaveBehind(field); if (way) { if (way === 'undo') stopAt(field, s.shown, s.caret ?? s.shown.length); s.isWriting = true; goToAStop(field, way); s.isWriting = false; } recolor(field); if (layers() && !s.isLaid) lay(field, true);
    Object.assign(s, { isIn: true, isShut: false, next: false, pressed: null, waits: [], isAsked: false, caret: e.target.selectionStart }); clearTimeout(s.telling); soon(field, { before: way || s.isComposing ? null : s.before, fields: panelOf(field) ? false : null }); shutThePanel(field); draw(field, s.lit);
  });
  document.addEventListener('compositionstart', e => { const field = typed(e); if (field) of(field).isComposing = true; });
  document.addEventListener('compositionend', e => { const field = typed(e), s = field && of(field); if (!field) return; s.isComposing = false; if (s.isIn) soon(field, { before: s.before }); });
  const giveRoom = (field, letters) => {
    const s = of(field), box = boxOf(field), end = box.value.length; if (!s.next || box.selectionStart !== end || box.selectionEnd !== end || isSpace(box.value.at(-1)) || $('.f-line', field).dataset.dim !== undefined || !/^[\p{L}(]/u.test(letters ?? '')) return; write(field, { from: end, cut: 0, letters: ' ' }, end + 1); s.next = false;
  };
  document.addEventListener('beforeinput', e => {
    const field = typed(e), s = field && of(field); if (!field || s.isWriting) return; if (/^insert(Text|CompositionText|FromPaste)$/.test(e.inputType)) { giveRoom(field, e.data); return; }
    if (s.hasShift || !/^insert(LineBreak|Paragraph)$/.test(e.inputType)) return; e.preventDefault(); if (!isAsleep(field)) enter(field);
  });

  const walk = (field, key) => {
    const rows = rowsIn(field), at = rows.findIndex(row => row.dataset.id === of(field).lit), to = row => light(field, row.dataset.id, true); if (!rows.length) return; if (at < 0) { to(rows.at(key === 'ArrowUp' ? -1 : 0)); return; }
    if (/Left|Right/.test(key)) { to(rows.at((at + (key === 'ArrowRight' ? 1 : -1)) % rows.length)); return; }
    const middle = row => { const { left, top, width, height } = sizeOf(row); return { row, x: left + width / 2, y: top + height / 2, high: height }; }, me = middle(rows[at]), isDown = key === 'ArrowDown', far = rows.map(middle).filter(({ y }) => isDown ? y > me.y + me.high / 2 : y < me.y - me.high / 2); if (!far.length) { to(rows.at(isDown ? 0 : -1)); return; }
    const line = far.reduce((best, { y }) => Math.abs(y - me.y) < Math.abs(best - me.y) ? y : best, Infinity); to(far.filter(({ y }) => Math.abs(y - line) < me.high / 2).sort((a, b) => Math.abs(a.x - me.x) - Math.abs(b.x - me.x))[0].row);
  };
  const A_LETTER_IN_THE_MAKING = 229;
  const isAGrid = field => /signs|chips|levels/.test(listOf(field)?.dataset.shape ?? '');
  addEventListener('keydown', e => {
    const inPanel = e.key === 'Escape' && e.keyCode !== A_LETTER_IN_THE_MAKING && e.target.closest?.('.f-fields') ? fieldAt(e.target) : null, field = inPanel ?? typed(e); if (!field) return; const s = of(field), done = () => { e.preventDefault(); e.stopImmediatePropagation(); }, isPlain = !e.shiftKey && !e.altKey && !e.ctrlKey && !e.metaKey; s.hasShift = e.shiftKey; if (e.keyCode === A_LETTER_IN_THE_MAKING) return;
    if (e.key === 'Escape') { if (panelOf(field)) toTheList(field); else if (s.isLaid) back(field); else if (isListed(field)) { s.isShut = true; s.waits = []; peek(field); draw(field); } else return; done(); return; } if (inPanel) return;
    if (e.key === ' ' && e.ctrlKey) { done(); s.isIn = true; s.isShut = s.next = false; s.caret = e.target.selectionStart; ask(field, { wish: 'list' }); return; }
    if (e.key === 'Enter' && !e.shiftKey) { done(); if (!e.repeat && !isAsleep(field)) enter(field); return; }
    if (e.key === 'Tab' && isPlain && !isAsleep(field)) { if (s.isRight && !s.soon && !s.waits.length && !litIn(field)) return; done(); const box = e.target; whenRight(field, () => { const row = litIn(field); if (row) take(field, row); else onward(box); }); return; }
    const isDown = e.key === 'ArrowDown', isUpright = /^Arrow(Up|Down)$/.test(e.key);
    if (isUpright && isPlain && (isListed(field) && rowsIn(field).length || !s.isRight)) { done(); s.isWalking = true; whenRight(field, () => walk(field, e.key)); return; }
    if (isDown && isPlain && s.caret === textOf(field).length && !isAsleep(field)) { done(); s.isShut = false; ask(field, { wish: 'list' }); return; }
    const isAtTheEnd = e.key === 'ArrowRight' && e.target.selectionStart === textOf(field).length, isAcross = /^Arrow(Left|Right)$/.test(e.key) && isPlain, step = () => { if (!litIn(field) || !isAGrid(field)) return; s.isWalking = true; walk(field, e.key); };
    if (isAcross && (s.isWalking && isAGrid(field) || isAtTheEnd) && !(s.isRight && !litIn(field))) { done(); whenRight(field, step); return; }
    if (!/^(Shift|Control|Alt|Meta)$/.test(e.key)) s.isWalking = false;
  }, true);
  const onward = box => { const able = all('a[href], button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), summary, [tabindex="0"]', box.closest('dialog[open]') ?? document).filter(el => el.tabIndex >= 0 && el.checkVisibility() && !el.closest('[inert]')); able[able.indexOf(box) + 1]?.focus(); };
  document.addEventListener('selectionchange', () => {
    const box = document.activeElement, field = box?.matches?.(LETTERS) ? fieldAt(box) : null, s = field && states.get(field); if (!s?.isIn || s.isWriting || s.soon || s.isPressing || s.isComposing) return; const { selectionStart: from, selectionEnd: to } = box;
    if (from !== to) { s.caret = from; if (isListed(field)) { s.isShut = true; draw(field); } return; } if (from === s.caret) return; Object.assign(s, { caret: from, pressed: null, next: false, isShut: !s.isLaid }); soon(field, {}); if (!s.isLaid) draw(field);
  });

  const FAR_ACROSS = 7, FAR_DOWN = 5;
  const wordAt = (field, x, y) => {
    let best = null; for (const span of all('.f-ink > [data-from]:not([data-ink=space])', field)) for (const at of span.getClientRects()) { const across = Math.max(at.left - x, 0, x - at.right), down = Math.max(at.top - y, 0, y - at.bottom); if (across <= FAR_ACROSS && down <= FAR_DOWN && (!best || across + down < best.far)) best = { far: across + down, from: +span.dataset.from, to: +span.dataset.to }; }
    return best;
  };
  const beside = (field, caret) => { Object.assign(of(field), { isIn: true, isShut: false, next: true, pressed: null, caret }); ask(field, { isFresh: true }); draw(field); };
  const onAWord = (field, { from, to }, caret) => {
    const s = of(field); s.caret = to - from < 2 ? to : Math.min(to - 1, Math.max(from + 1, caret)); if (s.isLaid) boxOf(field).setSelectionRange(s.caret, s.caret); else s.caret = caret; Object.assign(s, { isIn: true, isShut: false, next: false, pressed: { from, to } }); ask(field, { isFresh: true }); draw(field);
  };
  const isWithin = (field, el) => field.contains(el) && !el.closest('.f-end'), holds = '.f-list, .f-bar, .f-line, .f-own, .f-give';
  document.addEventListener('pointerdown', e => {
    const field = fieldAt(e.target); if (typed(e)) of(field).isPressing = true;
    for (const other of every()) { const s = of(other), isAway = other !== field || !isWithin(other, e.target); s.isLeft = isAway; if (isAway && s.isIn && !s.isLaid && !isWithin(other, document.activeElement)) leave(other); }
  }, true);
  for (const type of ['pointerup', 'pointercancel']) document.addEventListener(type, () => { const pressing = every().filter(field => of(field).isPressing); if (pressing.length) setTimeout(() => pressing.forEach(field => { of(field).isPressing = false; })); }, true);
  document.addEventListener('mousedown', e => { const field = fieldAt(e.target), part = e.target.closest?.(holds); if (field && states.has(field) && part && !e.target.closest('.f-end, .f-over') && document.activeElement === boxOf(field)) e.preventDefault(); }, true);

  const ACTS = {
    undo: step, clear, run: field => { if (!isAsleep(field)) whenRight(field, () => run(field)); }, close: back, 'fields-shut': toTheList
  };
  const sameIn = (field, by, which) => { const words = by.textContent; return () => { const now = all(which, field).find(each => !each.closest('[data-late], [data-was]') && each.textContent === words); if (now) mend(field, now); }; };
  document.addEventListener('click', e => {
    const field = fieldAt(e.target); if (!field || !states.has(field) || e.target.closest('.f-end, .f-along')) return; const s = of(field), box = boxOf(field), on = what => e.target.closest(what); s.isPressing = false;
    if (e.target === box) {
      if (panelOf(field)) { shutThePanel(field); ask(field, { fields: false }); } if (layers() && !s.isLaid) { open(field); return; }
      if (box.selectionStart !== box.selectionEnd) { Object.assign(s, { isIn: true, isShut: true, caret: box.selectionStart }); draw(field); return; } const word = wordAt(field, e.clientX, e.clientY); if (word) onAWord(field, word, box.selectionStart); else beside(field, box.selectionStart); return;
    }
    const row = on(ROW) ?? on('.f-join'), part = on('.f-part[data-from]'), mends = on('[data-mend]'), does = on('[data-does]'), to = on('[data-goes-to]');
    if (row) { if (isAsleep(field)) return; const { id } = row.dataset, isAWay = row.closest('.f-fields') !== null; whenRight(field, () => { const now = isAWay ? row.isConnected ? row : null : all(`${ROW}, .f-join`, field).find(each => each.dataset.id === id && !each.closest('[data-late], [data-was], .f-fields')); if (now) take(field, now); }); }
    else if (part) { const { from, to: end } = part.dataset; Object.assign(s, { pressed: { from: +from, to: +end }, caret: +end, isIn: true, isShut: false, next: false }); if (document.activeElement === box) box.setSelectionRange(+end, +end); ask(field, { isFresh: true }); draw(field, s.lit); }
    else if (mends) whenRight(field, sameIn(field, mends, '[data-mend]')); else if (does) ACTS[does.dataset.does](field);
    else if (to) { const pane = $('.f-all', field), section = all('[data-of]', pane).find(each => each.dataset.of === to.dataset.goesTo); pane.scrollTo({ top: section.offsetTop, behavior: PIU.calm() ? 'instant' : 'smooth' }); }
    else if (s.isLaid && on('.f-words')) field.toggleAttribute('data-wordy');
    else if (on('.f-field')) { if (layers() && !s.isLaid) { open(field); return; } if (on('button')) return; box.focus({ preventScroll: true }); toTheEnd(field); beside(field, box.value.length); }
  });
  document.addEventListener('click', e => { const by = e.target.closest?.(`${FIELD} .f-own [data-copy]`); if (by) by.dataset.copy = textOf(fieldAt(by)).trim(); }, true);

  document.addEventListener('focusin', e => { const field = typed(e), s = field && of(field); if (!field || s.isIn || s.isWriting || s.isPressing || layers()) return; Object.assign(s, { isIn: true, isShut: false, next: false, caret: e.target.selectionStart }); ask(field, { isFresh: true }); draw(field); });
  document.addEventListener('focusout', e => {
    const field = fieldAt(e.target), s = field && states.get(field); if (!s?.isIn || s.isLaid || s.isWriting || isWithin(field, e.relatedTarget)) return; if (isAFinger() && !e.relatedTarget && !s.isLeft) return;
    setTimeout(() => { if (s.isIn && !s.isLaid && !isWithin(field, document.activeElement) && document.hasFocus()) leave(field); });
  });

  const RESTS = 100;
  document.addEventListener('pointerover', e => { const row = e.pointerType === 'mouse' ? e.target.closest?.(`${FIELD} ${ROW}`) : null, field = row && fieldAt(row), s = field && states.get(field); if (!s) return; clearTimeout(s.rests); s.rests = setTimeout(() => { if (s.isRight && row.isConnected) peek(field, row.dataset.id); }, RESTS); });
  document.addEventListener('pointerout', e => { const list = e.pointerType === 'mouse' ? e.target.closest?.(`${FIELD} :is(.f-list, .f-fields)`) : null, field = list && fieldAt(list); if (field && states.has(field) && !list.contains(e.relatedTarget)) peek(field); });
  document.addEventListener('scroll', e => { const pane = e.target; if (pane.matches?.(`${FIELD} .f-rows`)) { const s = states.get(fieldAt(pane)); if (s && !pane.closest('[data-late]')) s.y = pane.scrollTop; return; } const field = fieldAt(document.activeElement); if (field && states.has(field) && isListed(field)) look(field, hang); }, { capture: true, passive: true });

  for (const type of ['resize', 'scroll']) window.visualViewport?.addEventListener(type, () => { const field = laid().at(-1); if (field) { fit(field); look(field, follow); } });
  addEventListener('resize', () => {
    for (const field of every()) {
      const s = of(field), box = boxOf(field), stays = () => { box.focus({ preventScroll: true }); box.setSelectionRange(s.caret, s.caret); };
      if (s.isLaid && !layers()) { lay(field, false); stays(); } else if (s.isIn && !s.isLaid && layers()) { lay(field, true); stays(); }
    }
    lookAtAll(every(), fold, follow, hang);
  });
  const again = () => lookAtAll(every(), fold, follow, hang); document.fonts?.ready.then(again); document.fonts?.addEventListener('loadingdone', again);

  const SOON = 300;
  PIU.afterADrop(() => setTimeout(() => { for (const field of every()) { const s = of(field), { wish, leaves, isLaid } = s.how; if (field.dataset.looks !== undefined) send(field, { looks: s.looks }); if (!s.soon && (s.isIn || !s.isRight)) ask(field, { wish: wish === 'run' ? 'fits' : wish, leaves, isLaid }); } }, SOON));
})();
