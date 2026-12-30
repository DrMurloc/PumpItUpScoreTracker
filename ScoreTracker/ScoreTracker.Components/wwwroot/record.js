(() => {
  const SET = '.piu-picks', PICK = `${SET} .pick > input`, held = new WeakMap(), setOf = pick => pick.closest(SET), picksOf = set => [...set.querySelectorAll('.pick > input')];
  const named = set => {
    const on = picksOf(set).find(pick => pick.checked); held.set(set, on);
    for (const words of set.querySelectorAll(':scope > .label > .said > [data-of]')) words.hidden = words.dataset.of !== on?.value;
    PIU.tapped?.(set);
  };
  const letGo = pick => { const set = setOf(pick); if (PIU.staysTapped(pick)) return; pick.checked = false; named(set); set.querySelector('[data-none]').dispatchEvent(new Event('change', { bubbles: true })); };
  addEventListener('change', e => { if (e.target.matches?.(PICK) && !e.target.checked) e.stopImmediatePropagation(); }, true);
  document.addEventListener('change', e => { if (e.target.matches?.(PICK)) named(setOf(e.target)); });
  document.addEventListener('click', e => { if (e.target.matches?.(PICK) && held.get(setOf(e.target)) === e.target) letGo(e.target); });

  const middle = pick => { const { left, top, width, height } = pick.getBoundingClientRect(); return { x: left + width / 2, y: top + height / 2 }; };
  const beyond = (pick, picks, by) => {
    const { x, y } = middle(pick), far = other => { const at = middle(other); return [Math.abs(at.y - y), Math.abs(at.x - x)]; };
    return picks.filter(other => (middle(other).y - y) * by > 4).map(other => [other, ...far(other)]).sort((a, b) => a[1] - b[1] || a[2] - b[2])[0]?.[0];
  };
  document.addEventListener('keydown', e => {
    const pick = e.target; if (!pick.matches?.(PICK) || e.ctrlKey || e.metaKey || e.altKey) return;
    if ([' ', 'Backspace', 'Delete'].includes(e.key) && pick.checked) { e.preventDefault(); letGo(pick); return; }
    const along = { ArrowLeft: -1, ArrowRight: 1 }[e.key], down = { ArrowUp: -1, ArrowDown: 1 }[e.key]; if (!along && !down && e.key !== 'Home' && e.key !== 'End') return;
    e.preventDefault(); const picks = picksOf(setOf(pick)).filter(each => !each.disabled), at = picks.indexOf(pick), isOneRow = new Set(picks.map(each => Math.round(middle(each).y))).size === 1;
    const to = e.key === 'Home' ? picks[0] : e.key === 'End' ? picks.at(-1) : down && !isOneRow ? beyond(pick, picks, down) : picks[(at + (along ?? down) + picks.length) % picks.length];
    if (!to || to === pick) return; to.focus(); if (!to.checked) to.click();
  });
  PIU.named = named;
  PIU.arrives(SET, named);
})();

(() => {
  const FIELD = '.piu-scorefield', REC = '.piu-rec', BOX = `${FIELD} > .slot > .digits > input`, FORM = '.piu-scoreform', TOP = '1000', USUALLY = 6, MOST = 7, MOST_WHEN_FREE = 9, AS_GOOD_AS_WHOLE = 1e-9, TOGETHER = 3, LEAST_WORTH_ZEROS = 100, ALOUD = 900;
  const $ = (what, within) => within.querySelector(what), states = new WeakMap(), stateOf = field => states.get(field) ?? states.set(field, { digits: '', isDrawn: false, hasTyped: false, isWriting: false }).get(field);
  const make = (tag, given, ...inside) => { const el = Object.assign(document.createElement(tag), given); el.append(...inside); return el; };
  const digitsOf = text => text.normalize('NFKC').replace(/\D/g, ''), isAtTheTop = digits => digits.startsWith(TOP), firstOf = digits => digits.length > USUALLY || isAtTheTop(digits) ? 1 : TOGETHER;
  const written = (number, comma) => number.toLocaleString('en').replaceAll(',', comma);
  const shape = (digits, comma) => { const first = firstOf(digits); return [digits.slice(0, first), digits.slice(first, first + TOGETHER), digits.slice(first + TOGETHER)].filter(Boolean).join(comma); };

  const read = field => {
    const { max, exact, free } = field.dataset, isFree = free !== undefined, box = $(':scope > .slot input', field), digits = digitsOf(box.value), number = +digits, places = isAtTheTop(digits) ? MOST : USUALLY;
    const isWhole = digits !== '' && (isFree || digits === exact || digits.length >= places), offer = !isWhole && (digits.length === TOGETHER || digits === TOP) && number >= LEAST_WORTH_ZEROS ? number * 1000 : null;
    const isTooHigh = isWhole && number > +max; return { box, digits, number, isWhole, offer, isTooHigh, counts: isWhole && !isTooHigh ? number : offer, left: isWhole || isFree ? 0 : places - digits.length };
  };
  const tappedIn = form => $('.pick > input:checked', form);
  const isBroken = field => {
    const form = field.closest(REC); if (!form) return field.dataset.broken !== undefined; if (form.dataset.letters !== undefined) return $('.broke input', form).checked;
    const { top, kept } = form.dataset, { counts } = read(field), tapped = tappedIn(form)?.value; return counts !== +field.dataset.max && (counts !== null && tapped === top ? kept : tapped) === undefined;
  };

  const lineOf = (field, { box, digits, number, isWhole, offer, isTooHigh, left }) => {
    const { best: had, better, overPass, said, refused, max, comma, words: all, lines, free, great } = field.dataset, words = JSON.parse(all), best = had === undefined ? null : +had, { hasTyped, isWriting } = stateOf(field), isHere = document.activeElement === box;
    if (isTooHigh) return { wrong: words.tooHigh.replace('{0}', written(+max, comma)) };
    if (refused !== undefined && !hasTyped && !digits) return { wrong: words.first };
    if (said && !isWriting) return { wrong: said, isSaid: true };
    if (offer !== null) return { offer: [words.offer, offer], text: overPass !== undefined && isBroken(field) ? words.overAPassBesideAnOffer : undefined, only: [words.only, number] };
    if (digits && !isWhole) return isHere && (refused === undefined || hasTyped) ? {} : { text: left === 1 ? words.oneShort : words.short.replace('{0}', left), only: [words.only, number] };
    if (!isWhole) return free !== undefined && overPass !== undefined && isBroken(field) ? { text: words.overAPass } : {};
    const isBetter = best !== null && (better === 'lower' ? number < best : number > best);
    if (better && best !== null && number !== best && !isBetter) return { text: better === 'higher' ? words.stays : words.above, number: Math.abs(best - number) };
    if (isBroken(field) && (!better || best === null || isBetter)) return { text: overPass === undefined ? '' : words.overAPass };
    if (best !== null && number < best) return { text: words.under, number: best - number };
    if (number === best) return { text: words.same };
    if (free !== undefined || better === 'lower') return {};
    if (number >= +max) return words.top ? { text: words.top } : {};
    const steps = JSON.parse(lines), at = steps.findIndex(([from]) => number >= from), [next, name] = steps[at - 1] ?? [+max, words.aPerfectGame];
    if (great) { const many = Math.floor((next - number - 1) / great + AS_GOOD_AS_WHOLE) + 1, count = written(many, comma), isOne = many === 1; return { text: (isOne ? words.oneGreatFrom : words.greatsFrom).replace('{0}', count).replace('{1}', name), part: isOne ? words.oneGreat : words.greats.replace('{0}', count) }; }
    return at > 0 ? { text: words.more.replace('{1}', steps[at - 1][1]), number: steps[at - 1][0] - number } : { text: words.perfect, number: max - number };
  };

  const button = (words, kind, mark, value) => { const b = make('button', { type: 'button', className: 'piu-btn' }, make('span', { className: 'label', textContent: words })); Object.assign(b.dataset, { kind, size: 'small', local: '', [mark]: value }); return b; };
  const bold = (words, number, comma) => { const [before, after] = words.split('{0}'); return make('span', {}, before, make('b', { textContent: written(number, comma) }), after); };
  const boldPart = (words, part) => { const [before, ...after] = words.split(part); return make('span', {}, before, make('b', { textContent: part }), after.join(part)); };
  const draw = (field, { wrong, isSaid, text, number, part, offer, only }) => {
    const line = $('.line', field), sign = $(':scope > .piu-icon', line), { comma } = field.dataset, put = ([words, value], ...look) => button(words.replace('{0}', written(value, comma)), ...look);
    sign?.toggleAttribute('hidden', !wrong); if (wrong) field.dataset.error = isSaid ? '' : 'itself'; else field.removeAttribute('data-error'); field.toggleAttribute('data-offer', !!offer);
    line.replaceChildren(...[sign, wrong && make('span', { textContent: wrong }), offer && put(offer, 'secondary', 'fill', offer[1]), text && (part ? boldPart(text, part) : number === undefined ? make('span', { textContent: text }) : bold(text, number, comma)), only && put(only, 'quiet', 'only', '')].filter(Boolean));
  };

  const paint = (field, isTyped = false) => {
    const now = read(field), { box, digits, number, isWhole, isTooHigh, left } = now, state = stateOf(field), { comma, lines, max } = field.dataset, slot = $('.grade', field), rest = $('.rest', field), said = lineOf(field, now); state.digits = digits;
    rest.replaceChildren(...left ? [make('i', { textContent: box.value }), ...Array.from({ length: left }, (_, at) => digits.length + at).flatMap(at => [...at === firstOf(digits) || at === firstOf(digits) + TOGETHER ? [make('b', { textContent: comma })] : [], make('u', { textContent: '0' })])] : []);
    const nearest = isTooHigh ? null : isWhole ? number : digits.length < TOGETHER ? null : isAtTheTop(digits) ? +max : digits.slice(0, TOGETHER) * 1000, grade = nearest === null ? undefined : JSON.parse(lines).find(([from]) => nearest >= from)?.[1];
    const was = $(':scope > :not([hidden])', slot)?.dataset.of; for (const each of slot.querySelectorAll(':scope > [data-of]')) each.hidden = each.dataset.of !== grade;
    field.toggleAttribute('data-guess', grade !== undefined && !isWhole); if (isTyped && grade && grade !== was) { slot.removeAttribute('data-hit'); void slot.offsetWidth; slot.dataset.hit = ''; }
    draw(field, said); if (said.wrong) box.setAttribute('aria-invalid', 'true'); else box.removeAttribute('aria-invalid');
    weigh(field.closest(REC)); clearTimeout(state.aloud); if (state.isDrawn) state.aloud = setTimeout(() => { $(':scope > [role=status]', field).textContent = [grade, ...[...$('.line', field).children].map(each => each.textContent)].filter(Boolean).join('. '); }, ALOUD);
  };
  const saveOf = form => document.querySelector(`[data-saves][form="${CSS.escape(form.id)}"]`);
  const weigh = form => {
    const save = form && saveOf(form); if (!save) return; const field = $(FIELD, form), { isTooHigh, counts } = read(field), isReady = form.dataset.letters !== undefined ? !isTooHigh && !!tappedIn(form) : counts !== null;
    if (isReady) save.removeAttribute('aria-disabled'); else save.setAttribute('aria-disabled', 'true'); save.toggleAttribute('data-breaks', isReady && isBroken(field));
  };
  const write = (box, digits, before) => {
    const { comma, free } = box.closest(FIELD).dataset; box.value = free !== undefined && digits ? written(+digits, comma) : shape(digits, comma); let at = 0; for (let seen = 0; at < box.value.length && seen < before; at++) if (/\d/.test(box.value[at])) seen++;
    if (document.activeElement === box) box.setSelectionRange(at, at);
  };

  addEventListener('input', e => {
    const box = e.target; if (!box.matches?.(BOX)) return; const field = box.closest(FIELD), state = stateOf(field), before = digitsOf(box.value.slice(0, box.selectionStart)).length, digits = digitsOf(box.value), isSame = digits === state.digits; state.hasTyped = true; state.isWriting = document.activeElement === box;
    if (e.isComposing) { paint(field, true); return; }
    if (isSame && e.inputType === 'deleteContentBackward' && before) write(box, digits.slice(0, before - 1) + digits.slice(before), before - 1);
    else if (isSame && e.inputType === 'deleteContentForward') write(box, digits.slice(0, before) + digits.slice(before + 1), before);
    else write(box, digits.slice(0, field.dataset.free === undefined ? MOST : MOST_WHEN_FREE), before);
    paint(field, true);
  }, true);
  document.addEventListener('compositionend', e => { if (e.target.matches?.(BOX)) PIU.type(e.target, e.target.value); });
  document.addEventListener('focusin', e => { if (e.target.matches?.(BOX)) paint(e.target.closest(FIELD)); });
  document.addEventListener('focusout', e => {
    const field = e.target.matches?.(BOX) && e.target.closest(FIELD); if (!field || e.relatedTarget && $('.line', field).contains(e.relatedTarget)) return; stateOf(field).isWriting = false;
    setTimeout(() => { if (field.isConnected) paint(field); });
  });
  PIU.arrives(`${FIELD} .line`, line => queueMicrotask(() => { const field = line.closest(FIELD); if (!field) return; const state = stateOf(field); state.hasTyped = false; paint(field); state.isDrawn = true; }));

  document.addEventListener('mousedown', e => { const at = document.activeElement; if (at?.matches(BOX) && (e.target.closest?.(`${FIELD} .line button`) || e.target.closest?.(`${REC} .pick`)?.closest(REC).contains(at))) e.preventDefault(); });
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${FIELD} :is(.line button, [data-refill])`), field = by?.closest(FIELD); if (!field) return; const { box, digits, number } = read(field);
    if (by.dataset.fill) box.value = by.dataset.fill; else if (by.dataset.only !== undefined) { field.dataset.exact = digits; box.value = written(number, field.dataset.comma); PIU.thatIsAll(box); }
    box.focus(); if (by.dataset.fill) box.dispatchEvent(new Event('input', { bubbles: true })); else paint(field);
  });

  document.addEventListener('keydown', e => {
    const box = e.key === 'Enter' && e.target.matches?.(`${FORM} ${BOX}`) ? e.target : null; if (!box) return; if (e.repeat) { e.preventDefault(); return; } if (!e.shiftKey) return;
    const form = box.closest(FORM), list = $('[data-result] select', form), save = $(':scope > .foot > [type=submit]', form); e.preventDefault();
    if (!save.matches('[aria-disabled=true], [aria-busy=true]') && list.value !== form.dataset.broken) { list.value = form.dataset.broken; list.dispatchEvent(new Event('change', { bubbles: true })); }
    save.click();
  });
  let sent = null, isFinger = false; const asItCame = new WeakSet();
  const repaint = part => { const form = part.closest(REC); if (form) paint($(FIELD, form)); };
  document.addEventListener('change', e => {
    if (e.target.matches?.(`${REC} .broke input`)) repaint(e.target); else if (e.target.matches?.(`${REC}:has(.broke :checked) .pick > input`)) $('.broke input', e.target.closest(REC)).click();
  });
  PIU.tapped = repaint;
  PIU.staysTapped = pick => {
    const form = pick.closest(REC), broke = form && $('.broke input', form); if (!form) return false; if (broke) { broke.click(); return true; }
    const field = $(FIELD, form); return read(field).counts === +field.dataset.max && form.dataset.byPlate === undefined;
  };
  PIU.arrives('[data-saves]', save => weigh(save.form));
  PIU.arrives(`${REC}[data-focus]`, form => { const box = $('.digits > input', form); box.focus({ preventScroll: true }); box.select(); asItCame.add(box); });
  document.addEventListener('input', e => asItCame.delete(e.target));
  document.addEventListener('pointerdown', e => { isFinger = e.pointerType === 'touch'; }, true);
  document.addEventListener('mousedown', e => { if (!isFinger && document.activeElement === e.target && asItCame.has(e.target)) e.preventDefault(); });
  document.addEventListener('click', e => { if (asItCame.delete(e.target)) e.target.select(); });
  PIU.arrives('.piu-result', card => { if (sent && !sent.isConnected && document.activeElement === document.body) card.focus({ preventScroll: true }); sent = null; });
  document.addEventListener('keydown', e => { if (e.key === 'Enter' && e.repeat && e.target.closest?.(REC)) e.preventDefault(); });
  addEventListener('submit', e => {
    const form = e.target; if (!form.matches?.(REC)) return; e.preventDefault(); const save = saveOf(form); stateOf($(FIELD, form)).isWriting = false;
    if (!save.matches('[aria-disabled=true], [aria-busy=true]')) { sent = form; return; }
    e.stopImmediatePropagation(); if (!save.matches('[aria-busy=true]')) $(form.dataset.letters === undefined ? '.digits > input' : '.pick > input', form).focus();
  }, true);
  document.addEventListener('submit', e => {
    if (!e.target.matches?.(FORM)) return; e.preventDefault();
    const field = $(FIELD, e.target), { box, isWhole, offer, isTooHigh } = read(field); stateOf(field).isWriting = false; if (offer === null && (!isWhole || isTooHigh)) box.focus();
  }, true);
})();
