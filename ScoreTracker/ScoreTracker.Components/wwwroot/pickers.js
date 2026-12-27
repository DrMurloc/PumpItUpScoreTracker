(() => {
  const PICKER = '.piu-picker', BOX = 'input[role=combobox]', OPTION = '.list [role=option]', HEIGHT = 432, NARROWEST = 320, EDGE = 16, small = matchMedia('(max-width: 699.98px), (max-height: 30rem) and (pointer: coarse)'), view = window.visualViewport, states = new WeakMap();
  const boxOf = p => p.querySelector(BOX), hitsOf = p => p.querySelector('.hits'), innerOf = p => p.querySelector(':scope > .in'), rowsOf = p => [...p.querySelectorAll(OPTION)], isFree = row => row.getAttribute('aria-disabled') !== 'true', markedOf = rows => rows.findIndex(row => row.getAttribute('aria-selected') === 'true');
  const stateOf = p => states.get(p) ?? states.set(p, { wants: false, takes: false, on: null }).get(p), isHeld = p => p.dataset.held !== undefined, isIn = p => p.contains(document.activeElement), isDown = p => p.closest('[data-offline]') !== null, isTyping = p => p.dataset.typing !== undefined;
  const hasSomething = p => isDown(p) || p.querySelector('.hits > .none:not([hidden], [data-line-down]), .list > *') !== null, nameOf = p => p.querySelector(':scope > .label')?.textContent.trim() || boxOf(p).getAttribute('aria-label') || boxOf(p).placeholder;

  const point = (p, row, sees = true) => {
    const box = boxOf(p), rows = rowsOf(p); for (const each of rows) each.setAttribute('aria-selected', String(each === row));
    if (!row) { box.removeAttribute('aria-activedescendant'); return; } box.setAttribute('aria-activedescendant', row.id); if (!sees) return;
    const list = p.querySelector('.hits > .list'), seen = list.getBoundingClientRect(), { top, bottom } = row.getBoundingClientRect();
    if (row === rows[0]) list.scrollTop = 0; else if (top < seen.top) list.scrollTop -= seen.top - top; else if (bottom > seen.bottom) list.scrollTop += bottom - seen.bottom;
  };
  const paint = () => {
    if (!window.CSS?.highlights) return; const ranges = [];
    for (const row of document.querySelectorAll(`${PICKER}:is([data-open], [data-held]) .hit[data-letters]`)) {
      const text = row.querySelector('.name')?.firstChild; if (text?.nodeType !== Node.TEXT_NODE) continue;
      for (const place of row.dataset.letters.split(' ')) { const [from, to] = place.split('-').map(Number); if (!(to <= text.length)) continue; const range = new Range(); range.setStart(text, from); range.setEnd(text, to); ranges.push(range); }
    }
    CSS.highlights.set('piu-found', new Highlight(...ranges));
  };
  const seat = p => {
    const inner = innerOf(p), hits = hitsOf(p); if (isHeld(p)) return;
    if (p.dataset.open === 'sheet') { inner.style.setProperty('--tall', `${Math.round(view?.height ?? innerHeight)}px`); inner.style.setProperty('--lift', `${Math.round(view?.offsetTop ?? 0)}px`); return; }
    const { top, bottom } = inner.getBoundingClientRect(); hits.style.width = `${Math.max(inner.offsetWidth, Math.min(NARROWEST, innerWidth - 20))}px`; hits.style.maxHeight = `${Math.min(HEIGHT, Math.max(innerHeight - bottom, top) - EDGE)}px`; PIU.place(hits, inner);
  };
  const seatAll = e => { if (!(e.target instanceof Element && e.target.closest('.hits'))) document.querySelectorAll(`${PICKER}[data-open]`).forEach(seat); };

  const open = p => {
    if (p.dataset.open) { seat(p); return; } const inner = innerOf(p), hits = hitsOf(p), box = boxOf(p);
    if (small.matches) {
      p.style.minHeight = `${p.offsetHeight}px`; hits.removeAttribute('popover'); p.dataset.open = 'sheet'; inner.popover = 'auto';
      for (const [name, value] of [['role', 'dialog'], ['aria-modal', 'true'], ['aria-label', nameOf(p)]]) inner.setAttribute(name, value);
      inner.showPopover(); box.focus({ preventScroll: true });
    } else { p.dataset.open = 'list'; hits.showPopover(); }
    box.setAttribute('aria-expanded', 'true'); seat(p); paint();
  };
  const shut = p => {
    if (!p.dataset.open || isHeld(p)) return; const inner = innerOf(p), hits = hitsOf(p), box = boxOf(p), wasSheet = p.dataset.open === 'sheet', had = isIn(p); delete p.dataset.open;
    if (wasSheet) {
      box.blur(); if (inner.matches(':popover-open')) inner.hidePopover(); for (const name of ['popover', 'role', 'aria-modal', 'aria-label']) inner.removeAttribute(name); p.style.minHeight = ''; hits.setAttribute('popover', 'manual');
      if (had) { p.tabIndex = -1; p.setAttribute('role', 'group'); p.setAttribute('aria-label', nameOf(p)); setTimeout(() => { if (document.activeElement === document.body) p.focus({ preventScroll: true }); }); }
    } else hits.hidePopover();
    box.setAttribute('aria-expanded', 'false'); point(p, null); paint();
  };
  const settle = p => { Object.assign(stateOf(p), { wants: false, takes: false }); shut(p); };

  const answered = p => {
    const state = stateOf(p); if (boxOf(p).value === (p.dataset.picked ?? '')) p.removeAttribute('data-typing'); if (!isHeld(p) && (!state.wants || !isIn(p))) return;
    if (hasSomething(p)) open(p); else if (p.dataset.open === 'list') shut(p);
    const rows = rowsOf(p), to = rows.find(row => isFree(row) && row.dataset.name === state.on) ?? rows.find(isFree); point(p, to); seat(p); paint();
    if (state.takes && p.dataset.found === boxOf(p).value.trim()) { state.takes = false; to?.click(); }
  };
  new MutationObserver(all => new Set(all.map(({ target }) => target)).forEach(answered)).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-answers'] });

  const take = (p, row) => {
    if (!isFree(row) || row.dataset.again !== undefined) return; const state = stateOf(p), box = boxOf(p); if (row.dataset.try) { PIU.write(box, row.dataset.try); return; }
    PIU.pickedIn(box, p.dataset.empties === undefined ? row.dataset.name : ''); p.removeAttribute('data-typing'); Object.assign(state, { wants: false, takes: false }); setTimeout(shut, 0, p);
    if (box.value && document.activeElement === box) box.select();
  };
  document.addEventListener('input', e => {
    const p = e.target.matches?.(BOX) && e.target.closest(PICKER); if (!p) return;
    Object.assign(stateOf(p), { wants: true, takes: false, on: null }); p.toggleAttribute('data-typing', e.target.value !== ''); if (e.isTrusted && (small.matches || isDown(p))) open(p);
  });
  document.addEventListener('click', e => {
    const p = e.target.closest?.(PICKER), row = e.target.closest?.(OPTION); if (!p || boxOf(p).disabled) return;
    if (row) { take(p, row); return; } if (e.target.closest('[data-leave]')) { if (!isHeld(p)) settle(p); return; }
    if (!e.target.closest('.piu-box') || e.target.closest('button') || p.dataset.open) return;
    stateOf(p).wants = true; if (!isTyping(p)) boxOf(p).select(); if (small.matches || hasSomething(p)) { open(p); point(p, rowsOf(p).find(isFree)); }
  });
  PIU.arrives(`${PICKER} .hits`, hits => hits.addEventListener('mousedown', e => e.preventDefault()));
  document.addEventListener('pointermove', e => { const row = e.pointerType === 'mouse' && e.target.closest?.(`${PICKER} ${OPTION}[aria-selected=false]`); if (row && isFree(row)) point(row.closest(PICKER), row, false); });
  document.addEventListener('focusout', e => { const p = e.target.closest?.(PICKER); if (p && !p.contains(e.relatedTarget)) setTimeout(() => { if (document.hasFocus() && !isIn(p)) settle(p); }); });
  document.addEventListener('toggle', e => { const p = e.newState === 'closed' && e.target.matches?.(`${PICKER} > .in`) && e.target.parentElement; if (p && p.dataset.open === 'sheet') settle(p); }, true);

  const ON_KEY = {
    move: (p, by) => {
      const state = stateOf(p), rows = rowsOf(p); state.wants = true; if (!p.dataset.open) { if (hasSomething(p)) { open(p); point(p, rows.find(isFree)); } return; } if (!rows.length) return;
      const to = rows[(markedOf(rows) + by + rows.length) % rows.length]; state.on = to.dataset.name; point(p, to);
    },
    take: (p, isHeldDown) => {
      const state = stateOf(p), rows = rowsOf(p), words = boxOf(p).value.trim(); if (isHeldDown) return;
      if (state.on !== null || !isTyping(p) || p.dataset.found === words) rows[markedOf(rows)]?.click(); else if (words && !isDown(p)) { state.takes = state.wants = true; PIU.tellNow(boxOf(p)); }
    },
    leave: p => { const isOpen = p.dataset.open && !isHeld(p); if (isOpen) shut(p); else { PIU.write(boxOf(p), p.dataset.picked ?? ''); p.removeAttribute('data-typing'); } Object.assign(stateOf(p), { wants: false, takes: false, on: null }); }
  };
  document.addEventListener('keydown', e => {
    const p = e.target.matches?.(BOX) && e.target.closest(PICKER); if (!p || e.keyCode === 229) return; const by = { ArrowDown: 1, ArrowUp: -1 }[e.key], isOpen = p.dataset.open !== undefined;
    if (by) { e.preventDefault(); ON_KEY.move(p, by); } else if (e.key === 'Tab') settle(p);
    else if (e.key === 'Enter' && (isOpen || isTyping(p))) { e.preventDefault(); ON_KEY.take(p, e.repeat); }
    else if (e.key === 'Escape' && (isOpen && !isHeld(p) || isTyping(p))) { e.preventDefault(); e.stopImmediatePropagation(); ON_KEY.leave(p); }
  }, true);
  document.addEventListener('components-reconnect-state-changed', () => document.querySelectorAll(PICKER).forEach(p => { stateOf(p).takes = false; }), true);
  document.addEventListener('scroll', seatAll, { capture: true, passive: true }); addEventListener('resize', seatAll); for (const type of ['resize', 'scroll']) view?.addEventListener(type, seatAll);

  document.addEventListener('click', e => {
    const chip = e.target.closest?.(`${PICKER} > .picks [data-remove]`)?.parentElement; if (!chip) return; const picks = chip.parentElement, at = [...picks.children].indexOf(chip);
    const gone = new MutationObserver(() => {
      if (chip.isConnected) return; gone.disconnect(); if (document.activeElement !== document.body) return;
      const next = picks.children[at] ?? picks.lastElementChild; if (next) next.querySelector('button').focus({ preventScroll: true }); else if (matchMedia('(hover: hover)').matches) boxOf(picks.closest(PICKER)).focus({ preventScroll: true });
    });
    gone.observe(picks, { childList: true });
  });
})();
(() => {
  const RANGE = '.piu-range', TRACK = `${RANGE} > .track`, SIDEWAYS = 6, NEAR = 10, $ = (what, within) => within.querySelector(what), $$ = (what, within) => [...within.querySelectorAll(what)];
  const partsOf = range => {
    const track = $(':scope > .track', range), from = $('[data-thumb=from]', track), to = $('[data-thumb=to], [data-thumb=value]', track), min = +to.min, max = +to.max, step = +to.step || 1, hasBubbles = range.dataset.bubbles !== undefined;
    const across = max - min + (from || hasBubbles ? step : 0) || 1, before = thumb => hasBubbles ? step / 2 : thumb === to && from ? step : 0;
    return { range, track, from, to, min, max, step, hasBubbles, across, before, placeOf: thumb => (+thumb.value - min + before(thumb)) / across };
  };
  const say = (node, words) => { if (node.firstChild) node.firstChild.nodeValue = words; };
  const paint = (range, moved) => {
    const { track, from, to, min, max, step, placeOf } = partsOf(range), { words, sentences, any } = range.dataset;
    if (from && +from.value > +to.value) { if (moved === from) from.value = to.value; else to.value = from.value; }
    const all = words ? JSON.parse(words) : null, [both, only, up, down] = JSON.parse(sentences), low = from ? +from.value : min, high = +to.value;
    const written = value => all ? all[Math.round((value - min) / step)] : value.toLocaleString(range.closest('[lang]')?.lang || 'en', { useGrouping: 'always', maximumFractionDigits: 3 }), put = (sentence, ...values) => values.reduce((text, value, at) => text.replace(`{${at}}`, () => written(value)), sentence);
    track.style.setProperty('--a', from ? placeOf(from).toFixed(5) : 0); track.style.setProperty('--b', placeOf(to).toFixed(5)); if (held?.track !== track) track.toggleAttribute('data-one', !!from && low === high);
    say($(':scope > output', range), any && low === min && high === max ? any : !from ? written(high) : low === high ? put(only, low) : any && high === max ? put(up, low) : any && low === min ? put(down, high) : put(both, low, high));
    for (const thumb of [from, to]) if (thumb) { thumb.setAttribute('aria-valuetext', written(+thumb.value)); $$('[data-of]', thumb.nextElementSibling).forEach(bubble => { bubble.hidden = +bubble.dataset.of !== +thumb.value; }); }
    $$('.hist > i', range).forEach((bar, at, bars) => { const value = bars.length > 1 ? min + (max - min) * at / (bars.length - 1) : min; bar.toggleAttribute('data-in', value > low - step / 2 && value < high + step / 2); });
  };
  const tell = (thumb, ...types) => { for (const type of types) thumb.dispatchEvent(new Event(type, { bubbles: true })); };

  let held = null;
  const grab = e => {
    const parts = partsOf(held.range), { track, from, to, min, step, across, placeOf } = parts, box = track.getBoundingClientRect(), half = $('.hand', track).offsetWidth / (from && !parts.hasBubbles ? 1 : 2), left = box.left + half, wide = box.width - 2 * half, at = (held.x - left) / wide;
    const thumb = from && at < (placeOf(from) + placeOf(to)) / 2 ? from : to, isNear = Math.abs(at - placeOf(thumb)) * wide < half + NEAR;
    Object.assign(held, parts, { isOn: true, thumb, left, wide, was: thumb.value, grip: isNear ? at - placeOf(thumb) : 0 }); track.dataset.held = '';
    if (!isNear) { thumb.value = min + Math[from || parts.hasBubbles ? 'floor' : 'round'](at * across / step) * step; tell(thumb, 'input'); }
    track.setPointerCapture(e.pointerId); thumb.focus({ preventScroll: true });
  };
  const pull = e => {
    const { track, thumb, from, to, min, max, step, across, before, left, wide, grip } = held, place = value => (value - min + before(thumb)) / across, was = thumb.value; thumb.dataset.lit = '';
    const at = Math.max(place(thumb === to && from ? +from.value : min), Math.min((e.clientX - left) / wide - grip, place(thumb === from ? +to.value : max)));
    thumb.value = min + Math.round((at * across - before(thumb)) / step) * step; if (thumb.value !== was) tell(thumb, 'input');
    track.style.setProperty(thumb === from ? '--a' : '--b', at.toFixed(5));
  };
  const drop = (e, isKept) => {
    if (held?.finger !== e.pointerId) return; if (!held.isOn) { if (!isKept) { held = null; return; } grab(e); }
    const { track, range, thumb, was } = held; held = null; delete track.dataset.held; delete thumb.dataset.lit; if (!isKept) thumb.value = was;
    if (thumb.value !== was) { paint(range, thumb); tell(thumb, 'change'); } else if (range.dataset.picks === undefined) paint(range, thumb); else PIU.settle(range);
  };

  document.addEventListener('input', e => { const range = e.target.type === 'range' && e.target.closest(RANGE); if (range) paint(range, e.target); });
  document.addEventListener('pointerdown', e => {
    const track = e.target.closest?.(TRACK); if (!track || e.button || held?.track.isConnected && held.finger !== e.pointerId || $('input:disabled, [data-waits]', track)) return;
    held = { track, range: track.parentElement, x: e.clientX, y: e.clientY, finger: e.pointerId }; if (e.pointerType === 'mouse') { e.preventDefault(); grab(e); }
  });
  document.addEventListener('pointermove', e => { if (held?.finger !== e.pointerId) return; const far = Math.abs(e.clientX - held.x); if (!held.isOn && (far < SIDEWAYS || far < Math.abs(e.clientY - held.y))) return; if (!held.isOn) grab(e); pull(e); });
  document.addEventListener('pointerup', e => drop(e, true));
  document.addEventListener('pointercancel', e => drop(e, false));
  document.addEventListener('keydown', e => {
    const by = { PageUp: 10, PageDown: -10 }[e.key], thumb = by && e.target.matches?.(`${RANGE} input`) && e.target; if (!thumb || thumb.dataset.waits !== undefined) return;
    e.preventDefault(); const was = thumb.value; thumb.value = +was + by * (+thumb.step || 1); if (thumb.value !== was) tell(thumb, 'input', 'change');
  });
  PIU.arrives(RANGE, range => { range.dataset.scripted = ''; });
  PIU.paint = paint;
})();
(() => {
  const MENU = '.piu-mix > .mixes', ROW = '[role=menuitemradio]', all = (what, within) => [...within.querySelectorAll(what)];
  const paintMix = list => {
    const picker = list.parentElement, menu = picker.querySelector(':scope > .mixes'), face = picker.querySelector(':scope > :is(.open, .pill)'), rows = all(ROW, menu), on = rows.find(row => row.dataset.mixIs === list.value), name = face.querySelector('.name');
    for (const row of rows) row.setAttribute('aria-checked', String(row === on)); picker.dataset.is = list.value;
    all('.logo[data-of]', face).forEach(logo => { logo.hidden = logo.dataset.of !== on?.dataset.logo; }); name.firstChild.nodeValue = on ? on.querySelector('.words > b').textContent : name.dataset.none;
  };
  const unfold = (menu, isOpen) => {
    const more = menu.querySelector(':scope > [data-more]'); if (!more) return; more.setAttribute('aria-expanded', String(isOpen));
    all(':scope > .old', menu).forEach(row => { row.hidden = !isOpen; if (row.matches('button')) row.disabled = !isOpen; });
  };
  document.addEventListener('click', e => {
    const more = e.target.closest?.(`${MENU} > [data-more]`); if (!more) return; e.preventDefault(); e.stopPropagation();
    const isOpen = more.getAttribute('aria-expanded') !== 'true'; unfold(more.parentElement, isOpen); if (isOpen) more.scrollIntoView({ block: 'start', behavior: PIU.calm() ? 'instant' : 'smooth' });
  }, true);
  document.addEventListener('click', e => {
    const row = e.target.closest?.(`${MENU} > ${ROW}`), picker = row?.closest('.piu-mix'), list = picker?.querySelector(':scope > select'); if (!row || row.getAttribute('aria-disabled') === 'true' || list.value === row.dataset.mixIs) return;
    const pick = () => { list.value = row.dataset.mixIs; list.dispatchEvent(new Event('change', { bubbles: true })); }; if (picker.dataset.bar === undefined) pick(); else PIU.mayLeave(picker.querySelector(':scope > .pill'), pick);
  });
  document.addEventListener('beforetoggle', e => { if (e.newState === 'open' && e.target.matches?.(MENU)) unfold(e.target, e.target.querySelector(':scope > .old[aria-checked=true]') !== null); }, true);
  document.addEventListener('toggle', e => { if (e.newState === 'open' && e.target.matches?.(MENU)) e.target.querySelector(':scope > [aria-checked=true]')?.scrollIntoView({ block: 'nearest' }); }, true);
  PIU.paintMix = paintMix;
})();
(() => {
  const DROP = '[data-drop]', CHOOSER = '.file-in', LONGEST_SIDE = 2400, QUALITY = .86, A_WHILE = 200, MB = 1e6, TAKES_TEXT = 'input, textarea, [contenteditable]', turns = new WeakMap(); let isHanding = false;
  const $ = (what, within) => within.querySelector(what), isOff = drop => drop.dataset.off !== undefined || drop.closest('[data-offline]') !== null, all = () => [...document.querySelectorAll(DROP)].filter(drop => !isOff(drop)), next = drop => { const turn = (turns.get(drop) ?? 0) + 1; turns.set(drop, turn); return turn; };
  const endingOf = ({ name }) => { const at = name.lastIndexOf('.'); return at < 0 ? '' : name.slice(at).toLowerCase(); }, isForAPhoto = drop => drop.dataset.photo !== undefined;
  const fits = (file, accept) => accept.split(',').map(kind => kind.trim().toLowerCase()).some(kind => kind.endsWith('/*') ? file.type.startsWith(kind.slice(0, -1)) : kind.startsWith('.') ? kind === endingOf(file) : kind === file.type);
  const say = (drop, { name, size }, more) => $('.box', drop).dispatchEvent(new CustomEvent('filegiven', { bubbles: true, detail: { name, size, ...more } }));

  const hide = drop => { const pic = $('.pic', drop), mine = $('[data-mine]', pic); if (!mine) return; URL.revokeObjectURL(mine.src); mine.remove(); pic.removeAttribute('data-given'); };
  const show = (drop, file) => { hide(drop); const pic = $('.pic', drop), mine = Object.assign(document.createElement('img'), { alt: '', src: URL.createObjectURL(file) }); mine.dataset.mine = ''; pic.append(mine); pic.dataset.given = ''; };
  const hand = (drop, file) => { const chooser = $(CHOOSER, drop), files = new DataTransfer(); files.items.add(file); chooser.files = files.files; isHanding = true; try { chooser.dispatchEvent(new Event('change', { bubbles: true })); } finally { isHanding = false; } };
  const madeSmaller = async (file, most) => {
    const photo = await createImageBitmap(file, { imageOrientation: 'from-image' }), by = Math.min(1, LONGEST_SIDE / Math.max(photo.width, photo.height)); if (by === 1 && file.size <= most) return file;
    const paper = Object.assign(document.createElement('canvas'), { width: Math.round(photo.width * by), height: Math.round(photo.height * by) }); paper.getContext('2d').drawImage(photo, 0, 0, paper.width, paper.height);
    const made = await new Promise(done => paper.toBlob(done, 'image/jpeg', QUALITY)), ending = endingOf(file); return made && made.size < file.size ? new File([made], `${ending ? file.name.slice(0, -ending.length) : file.name}.jpg`, { type: 'image/jpeg' }) : file;
  };
  const give = async (drop, file, isFolder = false) => {
    if (!file || isOff(drop)) return; const turn = next(drop), { accept, max } = drop.dataset, most = max * MB, refuse = problem => { hide(drop); say(drop, file, { problem }); }; let given = file;
    if (isFolder || !fits(file, accept)) { refuse(isFolder ? 'folder' : 'kind'); return; }
    if (isForAPhoto(drop)) {
      const slow = setTimeout(() => say(drop, file, { isBeingMadeSmaller: true }), A_WHILE); try { given = await madeSmaller(file, most); } catch { given = null; } finally { clearTimeout(slow); }
      if (turns.get(drop) !== turn) return; if (!given) { refuse('broken'); return; }
    }
    if (given.size > most) { refuse('size'); return; }
    if (isForAPhoto(drop)) show(drop, given); say(drop, file); hand(drop, given);
  };

  const carriesFiles = e => [...e.dataTransfer?.types ?? []].includes('Files'), dark = () => document.querySelectorAll(DROP).forEach(drop => { drop.removeAttribute('data-near'); drop.removeAttribute('data-over'); });
  const oddOne = (type, drop) => type.startsWith('image/') ? isForAPhoto(drop) ? '' : 'picture' : type.startsWith('video/') ? 'video' : !isForAPhoto(drop) || !type ? '' : type === 'application/pdf' ? 'pdf' : 'other';
  document.addEventListener('dragover', e => {
    if (!carriesFiles(e) || !document.querySelector(DROP)) return; e.preventDefault(); const on = e.target.closest?.(DROP), at = on && !isOff(on) ? on : null; e.dataTransfer.dropEffect = at ? 'copy' : 'none';
    for (const drop of all()) {
      drop.dataset.near = ''; if (drop !== at) { drop.removeAttribute('data-over'); continue; }
      const odd = oddOne(e.dataTransfer.items?.[0]?.type ?? '', drop), words = $('.let', drop); drop.dataset.over = odd ? 'no' : ''; words.firstChild.nodeValue = words.dataset[odd || (drop.dataset.drop === 'done' ? 'change' : 'add')];
    }
  });
  document.addEventListener('dragleave', e => { if (!e.relatedTarget) dark(); }); document.addEventListener('dragend', dark);
  document.addEventListener('drop', async e => {
    if (!carriesFiles(e) || !document.querySelector(DROP)) return; e.preventDefault(); dark(); const drop = e.target.closest?.(DROP), files = [...e.dataTransfer.files]; if (!drop) return;
    await give(drop, files.find(file => fits(file, drop.dataset.accept)) ?? files[0], e.dataTransfer.items?.[0]?.webkitGetAsEntry?.()?.isDirectory);
  });
  document.addEventListener('change', async e => {
    const drop = e.target.type === 'file' && e.target.closest(DROP); if (!drop || isHanding) return; e.stopImmediatePropagation(); const [file] = e.target.files; if (!e.target.matches(CHOOSER)) e.target.value = ''; await give(drop, file);
  }, true);
  document.addEventListener('paste', async e => {
    const [file] = e.clipboardData?.files ?? []; if (!file || e.target.matches?.(TAKES_TEXT) && e.clipboardData.types.includes('text/plain')) return;
    const there = all(), drop = e.target.closest?.(DROP) ?? (there.length === 1 ? there[0] : null); if (drop) { e.preventDefault(); await give(drop, file); }
  });
  document.addEventListener('click', e => {
    const by = e.target.closest?.(`${DROP} :is([data-gone], [data-again])`); if (!by) return; const drop = by.closest(DROP); if (by.dataset.gone !== undefined) { next(drop); hide(drop); } $(CHOOSER, drop).focus({ preventScroll: true });
  });
  new MutationObserver(changes => changes.forEach(({ target }) => { if (['empty', 'wrong'].includes(target.dataset.drop)) hide(target); })).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-drop'] });
  PIU.give = give;
})();
(() => {
  const BAR = '.piu-savebar:not([data-inline])', DEMO = '[data-page]', HOME = `${DEMO}, dialog, .piu-danger, .piu-page`, WRONG = '.piu-field[data-error], [data-problem]', BY_ITSELF = '[data-error=itself]', FIELD = ':is(input:not([type=hidden], [type=file]), select, textarea)', OFFLINE = '[data-offline]', A_PICK = '[role=option], [data-remove]';
  const ARRIVES = 300, A_BREATH = 700, SOON = 60, STANDS = 1500, WAITS = 2000, ROOM = 12, WORTH_SAVING = ['changed', 'failed', 'problems'], $ = (what, within) => within.querySelector(what), all = (what, within = document) => [...within.querySelectorAll(what)];
  const homeOf = el => el.closest(HOME) ?? document.body, bars = () => all(BAR), barAt = el => bars().find(bar => homeOf(bar) === homeOf(el)), wrongAt = bar => all(WRONG, homeOf(bar)).filter(each => homeOf(each) === homeOf(bar)), smooth = () => PIU.calm() ? 'auto' : 'smooth';
  const states = new WeakMap(), of = bar => states.get(bar) ?? states.set(bar, { was: 'none', last: null, wants: false, stopped: 0, touches: 0 }).get(bar); let going = null, isTelling = false, isFree = false;
  const hasChanges = bar => +bar.dataset.n > 0, isUnheard = bar => of(bar).touches > +bar.dataset.heard, mayHave = bar => hasChanges(bar) || isUnheard(bar);
  const holderOf = el => bars().find(bar => mayHave(bar) && (bar.closest(DEMO) ?? document.documentElement).contains(el)), unsaved = () => bars().find(bar => mayHave(bar) && !bar.closest(DEMO)) ?? null;
  const click = el => { isTelling = true; try { el.click(); } finally { isTelling = false; } }, press = (bar, what) => click($(`[data-${what}]`, bar));
  const tell = (bar, what) => { if (bar.closest(OFFLINE)) return; if (what === 'go') PIU.takeBack(homeOf(bar)); press(bar, what); };

  const paneOf = el => { for (let box = el.parentElement; box && box !== document.body; box = box.parentElement) if (/auto|scroll/.test(getComputedStyle(box).overflowY)) return box; return document.scrollingElement; };
  const uncover = bar => {
    const el = document.activeElement; if (bar.dataset.state === 'none' || homeOf(el) !== homeOf(bar) || bar.contains(el)) return;
    const over = (el.closest('.piu-setting') ?? el).getBoundingClientRect().bottom + ROOM - $('.in', bar).getBoundingClientRect().top; if (over > 0) paneOf(el).scrollBy({ top: over, behavior: smooth() });
  };
  const fieldsAt = bar => all(FIELD, homeOf(bar)).filter(field => homeOf(field) === homeOf(bar) && !field.closest('[data-saved]'));
  const undoWithoutTheLine = bar => { PIU.putBack(fieldsAt(bar)); Object.assign(of(bar), { owesAnUndo: true, touches: +bar.dataset.heard }); Object.assign(bar.dataset, { n: '0', state: 'none' }); };
  const goToTheFirst = bar => { const [wrong] = wrongAt(bar), field = wrong && ($(FIELD, wrong) ?? $('button', wrong)); if (!field) return; field.focus({ preventScroll: true }); wrong.scrollIntoView({ block: 'center', behavior: smooth() }); };
  const stop = (bar, wrong) => { of(bar).stopped = wrong; bar.dispatchEvent(new CustomEvent('savestopped', { bubbles: true, detail: { wrong } })); };

  const copyFor = (dialog, bar) => {
    const copy = bar.cloneNode(true), ask = $('.ask', copy); ask.setAttribute('aria-label', $('b', ask).textContent); ask.removeAttribute('aria-labelledby'); for (const each of [copy, ...all('[id]', copy)]) each.removeAttribute('id');
    Object.assign(copy.dataset, { inline: '', state: 'asking', copied: '' }); dialog.append(copy); return copy;
  };
  const end = () => { if (!going) return; const { bar, copy, was } = going; going = null; copy?.remove(); if (bar.dataset.state === 'asking') bar.dataset.state = was; };
  const ask = (bar, from, go) => {
    end(); const dialog = all('dialog:modal').at(-1), copy = dialog && !dialog.contains(bar) ? copyFor(dialog, bar) : null; going = { bar, from, go, copy, was: bar.dataset.state };
    if (!copy) bar.dataset.state = 'asking'; $('[data-stay]', copy ?? bar).focus({ preventScroll: true });
  };
  const askTheServer = bar => { if (!bar.closest(OFFLINE)) bar.dispatchEvent(new CustomEvent('savetouched', { bubbles: true, detail: { touches: of(bar).touches } })); };
  const allIsHeard = async bar => {
    const until = performance.now() + WAITS; PIU.tellAllIn(homeOf(bar)); askTheServer(bar);
    const isWaitedFor = () => isUnheard(bar) && !bar.closest(OFFLINE) && performance.now() < until; while (isWaitedFor()) await new Promise(done => setTimeout(done, SOON));
  };
  const askIfNeeded = async (bar, from, go) => { if (!hasChanges(bar)) await allIsHeard(bar); if (hasChanges(bar)) ask(bar, from, go); else go(); };
  const stay = (isAnswer = true) => { const { bar, from } = going; end(); if (isAnswer) from?.focus({ preventScroll: true }); if (bar.dataset.goesTo !== undefined) tell(bar, 'stay'); PIU.step?.(); };
  const leave = () => { const { bar, go } = going; end(); isFree = true; tell(bar, 'go'); go?.(); };
  const save = async bar => {
    if ($('[data-save]', bar).matches('[aria-busy=true]') || !await PIU.heard(homeOf(bar))) return;
    const wrong = wrongAt(bar); if (wrong.some(each => each.matches(BY_ITSELF))) { stop(bar, wrong.length); }
    if (wrong.length) { goToTheFirst(bar); return; }
    if (WORTH_SAVING.includes(bar.dataset.state)) { of(bar).wants = true; tell(bar, 'save'); }
  };

  const isDownThisPage = link => link.hash !== '' && link.href.split('#')[0] === location.href.split('#')[0], isWayOut = link => link.protocol.startsWith('http') && !isDownThisPage(link);
  const wayAt = el => { const way = el.closest('a[href]:not([target=_blank], [download]), [data-leaves]'); return way?.matches('a') && !isWayOut(way) ? null : way; };
  addEventListener('click', async e => {
    const at = e.target; if (isTelling || !at.closest) return; const bar = at.closest(BAR), isAnswer = going && (bar === going.bar || at.closest('[data-copied]')), mine = () => { e.preventDefault(); e.stopImmediatePropagation(); };
    if (isAnswer && at.closest('[data-stay]')) { mine(); stay(); return; }
    if (isAnswer && at.closest('[data-go]')) { mine(); leave(); return; }
    if (bar && at.closest('[data-save]') && !at.closest(OFFLINE)) { mine(); await save(bar); return; }
    if (bar && at.closest('[data-fix]')) { goToTheFirst(bar); return; }
    if (bar && at.closest('[data-undo]')) { if (!at.closest(OFFLINE)) { PIU.takeBack(homeOf(bar)); return; } mine(); undoWithoutTheLine(bar); return; }
    if (going && !going.copy && !bar && homeOf(at) === homeOf(going.bar)) stay(false);
    const way = isFree || !navigator.onLine || !PIU.isPlain(e) ? null : wayAt(at), holder = way && holderOf(way); if (!holder) return;
    mine(); const menu = way.closest(':popover-open'), by = menu ? PIU.openerOf(menu) : way; menu?.hidePopover(); await askIfNeeded(holder, by, () => click(way));
  }, true);
  addEventListener('keydown', e => { if (!going || e.key !== 'Escape') return; e.preventDefault(); e.stopImmediatePropagation(); stay(); }, true);
  document.addEventListener('close', e => { if (going?.copy && e.target.contains(going.copy)) end(); }, true);
  const isSavedByEnter = box => box.matches('input') && !box.matches('.piu-box[data-text] > [data-enter]') && barAt(box) !== undefined;
  document.addEventListener('writing', async e => { const box = e.detail.byEnter && $('input', e.target); if (box && isSavedByEnter(box)) await save(barAt(box)); });

  const say = bar => { const mine = of(bar), { state } = bar.dataset; clearTimeout(mine.aloud); mine.aloud = setTimeout(() => { $('.said', bar).textContent = ['none', 'asking'].includes(state) ? '' : $('.words', bar).textContent; }, state === 'changed' ? A_BREATH : SOON); };
  const goBack = bar => { const at = document.activeElement, { last } = of(bar); if (bar.contains(at) && at.matches(':focus-visible') && last?.isConnected) last.focus({ preventScroll: true }); };
  const goAway = bar => { const mine = of(bar); mine.leaves = setTimeout(() => { bar.dataset.out = ''; mine.leaves = setTimeout(() => { bar.dataset.state = 'none'; }, PIU.calm() ? 0 : ARRIVES); }, STANDS); };
  const turned = bar => {
    const mine = of(bar), { state } = bar.dataset, { was } = mine; if (state === was) return; mine.was = state; say(bar); clearTimeout(mine.leaves); bar.removeAttribute('data-out'); if (state === 'asking') return;
    if (was === 'asking' && going?.bar === bar && !going.copy) going = null;
    if (was === 'none') { isFree = false; bar.dataset.new = ''; setTimeout(() => bar.removeAttribute('data-new'), ARRIVES); requestAnimationFrame(() => uncover(bar)); }
    if (state === 'problems' && mine.wants) goToTheFirst(bar); if (state !== 'saving') mine.wants = false;
    if (state === 'saved' || state === 'none') goBack(bar); if (state === 'saved') goAway(bar);
  };
  const askTheBrowserWay = e => { if (unsaved() && !isFree) { e.preventDefault(); e.returnValue = ''; } };
  const guard = () => { removeEventListener('beforeunload', askTheBrowserWay); if (unsaved()) addEventListener('beforeunload', askTheBrowserWay); PIU.step?.(); };
  const recount = el => { const bar = barAt(el), stopped = bar && of(bar).stopped, left = stopped && wrongAt(bar).length; if (stopped && left !== stopped) stop(bar, left); };
  const seen = { 'data-state': turned, 'data-n': bar => { say(bar); guard(); }, 'data-heard': guard, 'data-goes-to': bar => { if (bar.dataset.goesTo !== undefined) ask(bar, document.activeElement); } };
  new MutationObserver(changes => changes.forEach(({ target, attributeName }) => { if (attributeName === 'data-error') recount(target); else if (target.matches(BAR)) seen[attributeName](target); }))
    .observe(document, { subtree: true, attributes: true, attributeFilter: ['data-error', ...Object.keys(seen)] });
  PIU.arrives(BAR, bar => { turned(bar); guard(); });
  document.addEventListener('focusin', e => { const bar = barAt(e.target); if (!bar || bar.contains(e.target)) return; of(bar).last = e.target; setTimeout(uncover, SOON, bar); });
  for (const type of ['pointerdown', 'focusin']) document.addEventListener(type, e => { const bar = e.target.closest && barAt(e.target); if (bar && !mayHave(bar)) fieldsAt(bar).forEach(field => PIU.rememberField(field)); }, true);
  for (const type of ['input', 'change', 'click']) document.addEventListener(type, ({ target }) => {
    const bar = target.closest && barAt(target); if (!bar || bar.contains(target) || type === 'click' && !target.closest(A_PICK)) return;
    const mine = of(bar); bar.dataset.heard = Math.min(bar.dataset.heard, mine.touches); mine.touches++; guard(); if (type !== 'input') setTimeout(askTheServer, 0, bar);
  }, true);
  document.addEventListener('components-reconnect-state-changed', e => { if (e.detail.state === 'hide') for (const bar of bars()) { if (of(bar).owesAnUndo) { of(bar).owesAnUndo = false; press(bar, 'undo'); } setTimeout(askTheServer, 0, bar); } }, true);
  document.addEventListener('input', () => { isFree = false; }, true);
  window.visualViewport?.addEventListener('resize', () => { const bar = barAt(document.activeElement ?? document.body); if (bar) setTimeout(uncover, SOON, bar); });
  Object.assign(PIU, { isSavedByEnter, mayLeave: async (from, go) => { const bar = isFree ? null : holderOf(from); if (bar) await askIfNeeded(bar, from, go); else go(); }, holdsBack: () => !isFree && unsaved() !== null, askOnBack: go => askIfNeeded(unsaved(), document.activeElement, go) });
})();
