(() => {
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const root = document.documentElement, main = $('#main'), nav = $('#nav'), toc = $('#toc');
  const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

  const { picked, pick } = window.Storybook;

  const press = (what, value) => { pick(what, value); $$(`[data-set-${what}]`).forEach(b => b.setAttribute('aria-pressed', String(b.getAttribute(`data-set-${what}`) === value))); };
  for (const what of ['mix', 'view']) {
    const offered = $$(`[data-set-${what}]`).map(b => b.getAttribute(`data-set-${what}`)); press(what, offered.includes(picked[what]) ? picked[what] : offered[0]);
    document.addEventListener('click', e => { const b = e.target.closest(`[data-set-${what}]`); if (b) press(what, b.getAttribute(`data-set-${what}`)); });
  }

  const STAGE = '.ex-stage, .duo-stage, [data-stage]', KEEP = 'style, script, svg, code, kbd, textarea, option, [translate=no], .piu-player, .piu-chart .name, .piu-chartrow .name';
  const ENDS = ['ación', 'mente', 'idades', 'ando', 'ciones', 'amiento'], written = new Map();
  const longer = text => {
    let i = text.length;
    return text.replace(/\p{L}{3,}/gu, word => { if (word.length < 5 && word === word.toUpperCase()) return word; const end = ENDS[i++ % ENDS.length]; return word.length < 4 ? word + end.slice(0, 2) : word.replace(/[aeiouy]$/, '') + end; });
  };
  const lengthen = text => {
    if (written.get(text)?.now === text.data || !text.data.trim() || !text.parentElement?.closest(STAGE) || text.parentElement.closest(KEEP)) return;
    const was = text.data, now = longer(was); written.set(text, { was, now }); text.data = now;
  };
  const lengthenIn = node => { if (node.nodeType === 3) lengthen(node); if (node.nodeType !== 1) return; const walk = document.createTreeWalker(node, NodeFilter.SHOW_TEXT), all = []; while (walk.nextNode()) all.push(walk.currentNode); all.forEach(lengthen); };
  const arriving = new MutationObserver(all => all.forEach(({ type, target, addedNodes }) => { if (type === 'characterData') lengthen(target); else addedNodes.forEach(lengthenIn); }));
  const longWords = on => {
    arriving.disconnect();
    if (on) { lengthenIn(main); arriving.observe(main, { subtree: true, childList: true, characterData: true }); return; }
    written.forEach(({ was, now }, text) => { if (text.data === now) text.data = was; }); written.clear();
  };
  const hardCases = () => {
    const on = picked.hard, count = $('#hard-btn b'); count.hidden = !on.size; count.textContent = on.size;
    $$('[data-hard]').forEach(box => { box.checked = on.has(box.dataset.hard); }); longWords(on.has('long'));
  };
  $('#hard').addEventListener('change', () => { pick('hard', new Set($$('[data-hard]:checked').map(box => box.dataset.hard))); hardCases(); });
  hardCases();

  main.addEventListener('click', e => { const a = e.target.closest('a[href^="#"], a[href^="/Charts/"], a[href^="/Login"], a[href^="/PiuGameLogin"]'); if (!a) return; e.preventDefault(); const to = a.getAttribute('href'); if (to[0] === '/' && a.closest('[data-trip]')) PIU.tell(a, to, true); a.closest('.pg-front')?.querySelectorAll('[data-went] > *').forEach(words => { words.hidden = !to.startsWith(words.dataset.of); }); const box = a.dataset.opens && document.getElementById(a.dataset.opens); if (box && !box.closest('[inert]')) box.showModal(); });

  const drawer = open => { root.toggleAttribute('data-nav-open', open); $('#nav-btn').setAttribute('aria-expanded', open); };
  $('#nav-btn').onclick = () => drawer(!root.hasAttribute('data-nav-open'));
  $('#nav-scrim').onclick = () => drawer(false);
  const here = $('.nav-link[aria-current]', nav).getBoundingClientRect(), menu = nav.getBoundingClientRect();
  if (here.top < menu.top + 40 || here.bottom > menu.bottom - 40) nav.scrollTop += here.top - menu.top - menu.height / 3;

  const parts = $$('.page-tabs a');
  const part = () => { const api = !!document.getElementById(location.hash.slice(1))?.closest('#api'); parts.forEach((a, i) => i === +api ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current')); };
  addEventListener('hashchange', part); part();
  let step = location.hash;
  addEventListener('hashchange', () => { step = location.hash; });
  addEventListener('popstate', e => { if (location.hash !== step) e.stopImmediatePropagation(); step = location.hash; });
  const seen = new IntersectionObserver(all => all.forEach(x => { if (x.isIntersecting) $$('a', toc).forEach(a => a.toggleAttribute('aria-current', a.dataset.to === x.target.id)); }), { rootMargin: '-80px 0px -70% 0px' });
  $$('#examples > section[id]').forEach(s => seen.observe(s));

  const color = code => esc(code).replace(/(&lt;!--[\s\S]*?--&gt;|@\*[\s\S]*?\*@)/g, '<i class="c-c">$1</i>')
    .replace(/(&lt;\/?)([A-Za-z][\w.-]*)/g, '$1<i class="c-t">$2</i>')
    .replace(/ ([@A-Za-z][\w:.-]*)=(&quot;(?:@L\[&quot;[\s\S]*?\]|[\s\S]*?)&quot;)/g, ' <i class="c-a">$1</i>=<i class="c-s">$2</i>');
  const withoutComments = el => {
    const copy = el.cloneNode(true), walk = document.createTreeWalker(copy, NodeFilter.SHOW_COMMENT), comments = []; while (walk.nextNode()) comments.push(walk.currentNode);
    comments.forEach(c => c.remove()); return copy.innerHTML;
  };
  const pretty = html => {
    const out = [], EMPTY = /^(img|input|br|hr|path|use|circle|rect|line|polyline|polygon|source|col)$/; let deep = 0;
    for (const [part] of html.replace(/>\s+</g, '><').matchAll(/<\/?[^>]+>|[^<]+/g)) {
      const t = part.trim(), shut = /^<\/([\w-]+)/.exec(t), open = /^<([\w-]+)/.exec(t), last = out.at(-1); if (!t) continue;
      if (shut) {
        if (EMPTY.test(shut[1])) continue; deep = Math.max(0, deep - 1);
        if (last?.open === shut[1]) { last.text += t; last.open = null; } else out.push({ text: '  '.repeat(deep) + t });
      } else if (open) {
        const alone = EMPTY.test(open[1]) || t.endsWith('/>'); out.push({ text: '  '.repeat(deep) + t, open: alone ? null : open[1] }); if (!alone) deep++;
      } else if (last?.open && t.length < 80) last.text += t; else out.push({ text: '  '.repeat(deep) + t });
    }
    return out.map(l => l.text).join('\n');
  };
  $$('.code:not(.play-code) code').forEach(code => { code.innerHTML = color(code.textContent); });
  document.addEventListener('click', async e => {
    const b = e.target.closest('.ex-bar button');
    if (b) {
      const ex = b.closest('.ex'), code = $('.code', ex), on = b.getAttribute('aria-pressed') !== 'true', pane = $(`[data-pane="${b.dataset.code}"]`, code);
      $$('.ex-bar button', ex).forEach(x => x.setAttribute('aria-pressed', x === b && on)); code.hidden = !on;
      $$('.code-pane', code).forEach(p => { p.hidden = p !== pane; });
      if (on && b.dataset.code === 'html') $('code', pane).innerHTML = color(pretty(withoutComments($(`.in-mix[data-of=${picked.mix}]`, ex) || $('.live', ex) || $('.ex-stage', ex))));
    }
    const c = e.target.closest('[data-copy-code]'); if (!c) return;
    try { await navigator.clipboard.writeText($('code', c.parentElement).textContent); c.textContent = 'Copied'; } catch { c.textContent = 'Select and copy'; }
    setTimeout(() => { c.textContent = 'Copy'; }, 1600);
  });

  PIU.arrives('[data-arrows]', box => {
    const cells = () => $$('.pg-icon', box), hidden = cell => cell.closest('[data-cut]') && cell.getBoundingClientRect().bottom > box.getBoundingClientRect().bottom - 80;
    const enter = cell => cells().forEach(each => { each.tabIndex = each === cell ? 0 : -1; }), settle = () => { const all = cells(); enter(all.find(each => each.getAttribute('tabindex') === '0') ?? all[0]); };
    const more = () => $('.pg-more button', box.parentElement); settle(); new MutationObserver(settle).observe(box, { subtree: true, childList: true });
    box.addEventListener('focusin', e => { const cell = e.target.closest('.pg-icon'); if (!cell) return; enter(cell); if (hidden(cell)) more().click(); });
    more().addEventListener('click', e => { if (e.isTrusted) cells().find(hidden)?.focus({ preventScroll: true }); }, true);
    box.addEventListener('keydown', e => {
      const all = cells(), at = all.indexOf(e.target.closest('.pg-icon')), way = { ArrowUp: -1, ArrowDown: 1 }[e.key]; if (at < 0) return; const on = all[at].getBoundingClientRect();
      const near = way && all.map(each => [each, each.getBoundingClientRect()]).filter(([, a]) => way * (a.top - on.top) > 2).sort(([, a], [, b]) => way * (a.top - b.top) || Math.abs(a.left - on.left) - Math.abs(b.left - on.left))[0]?.[0];
      const to = { ArrowLeft: all[at - 1], ArrowRight: all[at + 1], Home: all[0], End: all.at(-1) }[e.key] ?? near; if (to) { e.preventDefault(); to.focus(); }
    });
  });

  let beat = 0;
  const tellCard = state => $('#components-reconnect-modal').dispatchEvent(new CustomEvent('components-reconnect-state-changed', { detail: { state } }));
  const tries = n => {
    if (n > 12) { tellCard('failed'); return; } $('#components-reconnect-current-attempt').textContent = n; $('#components-reconnect-max-retries').textContent = 12;
    tellCard(n === 1 ? 'show' : 'retrying'); beat = setTimeout(tries, n < 4 ? 450 : 3000, n + 1);
  };
  const plugIn = () => { clearTimeout(beat); if (root.dataset.offline !== undefined) tellCard('hide'); };
  document.addEventListener('click', e => {
    const by = e.target.closest('[data-cable]'); if (!by) return; const isOut = by.dataset.cable === 'out';
    if (isOut) tries(1); else plugIn(); $(`[data-cable=${isOut ? 'in' : 'out'}]`, by.parentElement).focus({ preventScroll: true });
  });
  document.addEventListener('close', e => { if ($('[data-cable]', e.target)) plugIn(); }, true);

  PIU.arrives('[data-drawn] [popover]:not([data-shut] *)', box => {
    const by = $(`[popovertarget="${box.id}"]`); box.removeAttribute('popover'); box.dataset.inline = ''; if (box.closest('.ex-phone, [data-drawn=sheet]')) box.dataset.sheet = ''; if (!by) return; by.removeAttribute('popovertarget'); by.dataset.opened = '';
    if (by.closest('.piu-chart, .piu-chartrow, .piu-table, .piu-dialog')) by.closest('.pg-scene, [data-drawn=sheet]')?.append(box);
    const scene = by.closest('.pg-scene'); if (!scene) return;
    const hang = () => {
      box.style.left = box.style.top = '0'; const o = box.getBoundingClientRect(), at = PIU.spotOf(by), room = scene.getBoundingClientRect(), isPhone = scene.matches('.pg-phone'), k = isPhone ? room.width / scene.offsetWidth || 1 : 1;
      const x = room.left + scene.clientLeft * k, y = room.top + scene.clientTop * k, wide = scene.clientWidth * k, high = scene.clientHeight * k, edge = isPhone ? 10 * k : 0;
      const below = at.bottom - y + 6 * k, isAbove = isPhone && below + o.height > high, top = isAbove ? at.top - y - o.height - 6 * k : below;
      box.style.left = `${Math.max(edge, Math.min(at.left - x, wide - o.width - edge)) / k}px`; box.style.top = `${top / k}px`; if (!isPhone) scene.style.minHeight = `${top + o.height}px`;
    };
    new ResizeObserver(() => requestAnimationFrame(hang)).observe(scene);
  });
  $$('[data-drawn] dialog').forEach(d => {
    const box = Object.assign(document.createElement('div'), { id: d.id, className: d.className }); Object.assign(box.dataset, d.dataset, { inline: '' }, d.closest('.ex-phone') && { shape: 'sheet' });
    box.setAttribute('role', 'group'); box.setAttribute('aria-labelledby', d.getAttribute('aria-labelledby')); box.append(...d.childNodes); d.replaceWith(box);
  });
  $$('.pg-corner').forEach(scene => { const foot = $('.foot', scene); new ResizeObserver(() => scene.style.setProperty('--pg-dock', `${foot.offsetHeight + 12}px`)).observe(foot); });
  const nameParts = box => {
    const draw = () => {
      const all = box.getBoundingClientRect(), card = box.firstElementChild.getBoundingClientRect(); if (!all.width) return;
      for (const name of $$(':scope > b', box)) {
        const piece = $(name.dataset.of, box)?.getBoundingClientRect(), line = name.nextElementSibling, left = name.dataset.side === 'left', isCover = name.dataset.of === '.cover'; if (!piece) continue;
        const y = piece.top + piece.height * (isCover ? .52 : .5) - all.top; name.style.top = `${y}px`; line.style.top = `${Math.round(y)}px`;
        const at = name.getBoundingClientRect(), from = left ? at.right - all.left + 8 : (isCover ? card.right - 14 : piece.right) - all.left + 3, to = left ? piece.left - all.left - 3 : at.left - all.left - 8;
        line.style.left = `${from}px`; line.style.width = `${Math.max(0, to - from)}px`;
      }
    };
    new ResizeObserver(draw).observe(box); void document.fonts.ready.then(draw); new MutationObserver(draw).observe(root, { attributes: true, attributeFilter: ['data-mix'] });
  };
  PIU.arrives('[data-names-parts]', nameParts);
  const onNextFrame = does => new ResizeObserver(all => requestAnimationFrame(() => does(all)));
  const onView = does => new MutationObserver(does).observe(root, { attributes: true, attributeFilter: ['data-view'] });
  const stageOf = part => { let box = part.parentElement; while (/^(contents|none)$/.test(getComputedStyle(box).display)) box = box.parentElement; return box; };
  const roomIn = box => { const { paddingLeft, paddingRight } = getComputedStyle(box); return box.clientWidth - parseFloat(paddingLeft) - parseFloat(paddingRight); };
  const fit = part => { const width = +part.dataset.fits, room = roomIn(stageOf(part)); if (room <= 0) return; part.style.width = `${width}px`; part.style.zoom = Math.min(1, room / width); };
  const rooms = new ResizeObserver(all => all.forEach(({ target }) => $$('[data-fits]', target).forEach(fit)));
  const fitted = new MutationObserver(all => all.forEach(({ target }) => fit(target)));
  PIU.arrives('[data-fits]', part => {
    const stage = stageOf(part), room = roomIn(stage), slide = part.closest('.live:not([inert])')?.querySelector('input[type=range]');
    fit(part); fitted.observe(part, { attributes: true, attributeFilter: ['data-fits'] }); rooms.observe(stage);
    if (slide && slide.value !== part.dataset.onAPhone && room > 0 && room < 480) { slide.value = part.dataset.onAPhone; slide.dispatchEvent(new Event('input', { bubbles: true })); }
  });
  $$('[data-measures]').forEach(size => {
    const row = size.parentElement, says = size.firstElementChild, measure = () => { const width = $(size.dataset.measures, row).getBoundingClientRect().width; if (!width) return; says.style.width = `${width}px`; says.textContent = Math.round(width); };
    new ResizeObserver(measure).observe(row);
  });
  $$('[data-drags]').forEach(box => {
    const range = $('input[type=range]', box), says = $('output', box), part = box.lastElementChild, draw = () => { says.textContent = range.value; part.style.width = `${range.value / 16}rem`; };
    range.addEventListener('input', draw);
    new ResizeObserver(() => { const room = Math.min(640, Math.round(range.offsetWidth)), isFull = range.value === range.max; if (!room) return; range.max = room; if (isFull || range.value > room) range.value = room; draw(); }).observe(range);
  });
  PIU.arrives('[data-starts-in]', pane => { pane.scrollTop += $(pane.dataset.startsIn, pane).getBoundingClientRect().top - pane.getBoundingClientRect().top; });
  PIU.arrives('[data-reads-at]', card => {
    const stop = $$('.plot [data-stop]', card)[card.dataset.readsAt], { left, top, width, height } = stop.getBoundingClientRect();
    stop.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, pointerType: 'mouse', clientX: left + width / 2, clientY: top + height / 2 }));
  });
  PIU.arrives('[data-scrolled] .scroll', pane => { pane.scrollLeft = pane.closest('[data-scrolled]').dataset.scrolled; });
  addEventListener('load', () => $$('[data-presses]').forEach(box => $(box.dataset.presses, box).click()));

  $$('[data-types]').forEach(by => by.addEventListener('click', () => {
    const letters = [...by.dataset.types], places = $$('[data-typed]', by.closest('section')).map(place => ({ box: $('input', place), says: $('output b', place), isLate: place.dataset.typed === 'late' }));
    const show = ({ box, says }, text) => { box.value = text; says.textContent = text.length; };
    by.disabled = true; places.forEach(place => show(place, ''));
    const typing = setInterval(() => {
      const letter = letters.shift();
      for (const place of places) { const text = place.box.value + letter; show(place, text); if (place.isLate) setTimeout(show, 300, place, text); }
      if (!letters.length) { clearInterval(typing); setTimeout(() => { by.disabled = false; }, 400); }
    }, 1000 / 12);
  }));
  const FORM = '.piu-scoreform', LIVE = '.live:not([inert])', scoreOf = form => $('.piu-scorefield .digits > input', form), type = (box, text, inputType) => { box.value = text; box.dispatchEvent(new InputEvent('input', { bubbles: true, inputType })); };
  const pickResult = (form, words) => { const list = $('[data-result] select', form); if (list.value === words) return; list.value = words; list.dispatchEvent(new Event('change', { bubbles: true })); };
  PIU.arrives(`[data-begins] ${LIVE}:has(${FORM})`, live => {
    const begins = live.closest('[data-begins]').dataset.begins.split(',').map(each => each.split('|')), forms = $$(FORM, live), heard = new MutationObserver(() => {
      if (!forms.every(form => +scoreOf(form).dataset.heard && +$('[data-result]', form).dataset.picks)) return; heard.disconnect(); live.removeAttribute('aria-busy');
    });
    live.setAttribute('aria-busy', 'true'); heard.observe(live, { subtree: true, attributes: true, attributeFilter: ['data-heard', 'data-picks'] });
    forms.forEach((form, at) => { const [number, result] = begins[at], box = scoreOf(form); type(box, number); box.dispatchEvent(new Event('change', { bubbles: true })); pickResult(form, result === 'Broken' ? form.dataset.broken : result); });
  });
  let typing = 0;
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-types-score]'); if (!by) return; const live = by.closest('.live'), mine = ++typing; if (!$(FORM, live)) $('.pg-saved button', live).click();
    const digits = [...by.dataset.typesScore], next = () => {
      const form = $(FORM, live); if (mine !== typing) return; if (!form) { setTimeout(next, 130); return; }
      const box = scoreOf(form); if (digits.length === by.dataset.typesScore.length) { if ($('[data-result] select', form).value === form.dataset.broken) pickResult(form, ''); box.focus({ preventScroll: true }); type(box, ''); }
      type(box, box.value + digits.shift(), 'insertText'); if (digits.length) setTimeout(next, 130);
    }; next();
  });
  document.addEventListener('mousedown', e => { if (e.target.closest?.('.pg-keys')) e.preventDefault(); });
  document.addEventListener('click', e => {
    const key = e.target.closest?.('.pg-keys > button'), box = key && scoreOf(key.closest('.pg-sheet')); if (!key) return; const isBack = key.dataset.digit === '';
    if (document.activeElement !== box) { box.focus({ preventScroll: true }); box.setSelectionRange(box.value.length, box.value.length); }
    if (isBack && box.selectionStart === box.selectionEnd && box.selectionStart) box.setSelectionRange(box.selectionStart - 1, box.selectionEnd);
    box.setRangeText(key.dataset.digit, box.selectionStart, box.selectionEnd, 'end'); box.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: isBack ? 'deleteContentBackward' : 'insertText' }));
  });
  PIU.arrives('[data-written-as] input', box => { box.type = 'text'; box.readOnly = true; box.value = box.closest('[data-written-as]').dataset.writtenAs; });
  const RESULTS = [['PERFECT', 972, 'perfect'], ['GREAT', 13, 'great'], ['GOOD', 1, 'good'], ['BAD', 0, 'bad'], ['MISS', 1, 'miss'], ['MAX COMBO', 958, '']];
  const photograph = async wide => {
    await document.fonts.load('700 40px "Barlow Condensed"'); const photo = Object.assign(document.createElement('canvas'), { width: wide, height: Math.round(wide * .75) }), brush = photo.getContext('2d'), scale = wide / 1000, color = name => getComputedStyle(root).getPropertyValue(`--${name}`).trim();
    const write = (words, x, y, size, ink = 'mix-ink', isAtTheEnd = false) => { brush.font = `700 ${size}px "Barlow Condensed", sans-serif`; brush.fillStyle = color(ink); brush.textAlign = isAtTheEnd ? 'right' : 'left'; brush.fillText(words, x, y); };
    brush.scale(scale, scale);
    const room = brush.createRadialGradient(500, 380, 200, 500, 380, 620); room.addColorStop(0, color('mix-surface-muted')); room.addColorStop(1, color('mix-bg')); brush.fillStyle = room; brush.fillRect(0, 0, 1000, 750);
    brush.save(); brush.transform(.98, .04, -.025, .985, 26, -10); brush.fillStyle = color('mix-surface'); brush.fillRect(80, 80, 840, 590); const cover = brush.createLinearGradient(120, 130, 450, 316); cover.addColorStop(0, color('judg-perfect')); cover.addColorStop(1, color('mix-surface-muted')); brush.fillStyle = cover; brush.fillRect(120, 130, 330, 186);
    write('4NT', 120, 372, 58); write('S22', 450, 372, 58, 'judg-bad', true); RESULTS.forEach(([name, count, kind], at) => { write(name, 510, 178 + at * 52, 40, kind ? `judg-${kind}` : 'mix-ink'); write(`${count}`, 880, 178 + at * 52, 44, 'mix-ink', true); }); write('977,427', 120, 590, 150);
    brush.restore(); return photo;
  };
  const fileOf = async ({ gives, weighs, wide, holds }) => {
    const photo = wide && await photograph(+wide), parts = photo ? [await new Promise(done => photo.toBlob(done, 'image/jpeg', .9))] : [holds ?? 'x'], type = wide ? 'image/jpeg' : gives.endsWith('.pdf') ? 'application/pdf' : gives.endsWith('.csv') ? 'text/csv' : '', file = new File(parts, gives, { type });
    return file.size < weighs ? new File([file, new Uint8Array(weighs - file.size)], gives, { type }) : file;
  };
  const made = new WeakMap(), ready = by => made.get(by) ?? made.set(by, fileOf(by.dataset)).get(by); let carried = null, small = null;
  const pictured = () => small ??= photograph(240), copyOf = photo => { const copy = Object.assign(document.createElement('canvas'), { width: photo.width, height: photo.height }); copy.getContext('2d').drawImage(photo, 0, 0); return copy; };
  PIU.arrives('.pg-file', async by => {
    let file = null; const make = async () => { file = await ready(by); }; for (const type of ['pointerenter', 'focus']) by.addEventListener(type, make, { once: true });
    by.addEventListener('dragstart', e => { if (!file) { e.preventDefault(); return; } carried = file; e.dataTransfer.setData('text/plain', file.name); e.dataTransfer.effectAllowed = 'copy'; }); by.addEventListener('dragend', () => { carried = null; });
    if (by.dataset.wide) $('.at', by).append(copyOf(await pictured()));
  });
  PIU.arrives(':is(.states, .ex-phone, .duo-stage) .piu-drop .pic > img', async picture => { if ($('.pg-file')) picture.src = (await pictured()).toDataURL('image/jpeg', .9); });
  PIU.arrives('.piu-drop[data-over=no] .let', words => { words.firstChild.nodeValue = words.dataset.pdf; });
  for (const type of ['dragover', 'drop']) main.addEventListener(type, e => {
    if (!carried || !e.isTrusted) return; e.preventDefault(); e.stopPropagation(); const files = new DataTransfer(); files.items.add(carried);
    e.target.dispatchEvent(new DragEvent(type, { bubbles: true, cancelable: true, dataTransfer: files })); e.dataTransfer.dropEffect = e.target.closest('.piu-drop') ? 'copy' : 'none';
  });
  document.addEventListener('click', async e => {
    const by = e.target.closest?.('.pg-file'); if (!by) return; const drop = $('.piu-drop', by.closest('.live')), words = $('.let', drop), isFine = drop.dataset.photo !== undefined ? !!by.dataset.wide : by.dataset.gives.endsWith('.csv');
    drop.dataset.over = isFine ? '' : 'no'; words.firstChild.nodeValue = words.dataset[isFine ? 'add' : by.dataset.gives.endsWith('.pdf') ? 'pdf' : by.dataset.wide ? 'picture' : 'other'];
    const [file] = await Promise.all([ready(by), new Promise(done => setTimeout(done, 260))]); drop.removeAttribute('data-over'); await PIU.give(drop, file);
  });
  const searchIn = part => $('[role=combobox]', part);
  const holdList = (picker, as) => { picker.dataset.held = picker.dataset.open = as; $('.hits', picker).removeAttribute('popover'); searchIn(picker).setAttribute('aria-expanded', 'true'); };
  const letGo = picker => {
    for (const name of ['data-held', 'data-open']) picker.removeAttribute(name);
    $('.hits', picker).setAttribute('popover', 'manual'); searchIn(picker).setAttribute('aria-expanded', 'false'); searchIn(picker).removeAttribute('aria-activedescendant');
  };
  const BEGUN = '[data-begins] .piu-picker[data-held=list]';
  PIU.arrives('.piu-picker[data-held]', picker => { holdList(picker, picker.dataset.held); picker.dataset.answers ??= ''; });
  PIU.arrives('[data-begins] .live:not([inert]) .piu-picker', picker => {
    const all = $$('.piu-picker', picker.closest('.in-mix, .live')); holdList(picker, picker.dataset.held ?? 'list');
    PIU.write(searchIn(picker), picker.closest('[data-begins]').dataset.begins.split('|')[all.indexOf(picker)]);
  });
  document.addEventListener('pointerdown', e => $$(BEGUN).forEach(picker => { if (!picker.contains(e.target) || e.target.closest('.piu-box')) letGo(picker); }), true);
  document.addEventListener('keydown', e => { const picker = e.target.closest?.(BEGUN); if (picker && !['ArrowUp', 'ArrowDown', 'Enter', 'Tab', 'Shift'].includes(e.key)) letGo(picker); }, true);
  document.addEventListener('click', e => { const row = e.target.closest?.(`${BEGUN} [role=option]`); if (row) setTimeout(letGo, 0, row.closest('.piu-picker')); });
  document.addEventListener('pointerdown', e => {
    const key = e.target.closest?.('[data-key]')?.dataset.key; if (!key) return; e.preventDefault(); const box = searchIn(e.target.closest('.in-mix, .live')); PIU.type(box, key === 'back' ? box.value.slice(0, -1) : box.value + key);
  });
  document.addEventListener('input', e => { if (e.target.closest?.('[data-asks-each-letter]')) PIU.tellNow(e.target); });
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-types-fast]'); if (!by) return; const letters = [...by.dataset.typesFast], box = searchIn(by.closest('.in-mix, .live')); let typed = ''; box.focus({ preventScroll: true });
    const typing = setInterval(() => { typed += letters.shift(); PIU.type(box, typed); if (!letters.length) clearInterval(typing); }, 90);
  });
  PIU.arrives('[data-shows-its-end] textarea', box => { box.scrollTop = box.scrollHeight; });
  const toFirstWrong = form => $('.piu-field[data-error] input', form)?.focus(); let saved = null;
  document.addEventListener('focusin', e => e.target.closest('[data-form]')?.querySelector('[data-force=focus]')?.removeAttribute('data-force'));
  document.addEventListener('click', e => { if (!e.target.closest('[data-form] > .foot .piu-btn')) return; saved = e.target.closest('[data-form]'); toFirstWrong(saved); });
  PIU.arrives('[data-form] .piu-field > .error', error => { if (!saved?.contains(error)) return; toFirstWrong(saved); saved = null; });

  PIU.arrives('[data-fades-out]', pane => {
    const look = () => { const end = pane.getBoundingClientRect().bottom - 90; $$('[data-chart], summary', pane).forEach(part => { part.inert = part.getBoundingClientRect().top > end; }); };
    new MutationObserver(look).observe(pane, { subtree: true, childList: true }); new ResizeObserver(look).observe(pane.firstElementChild); look();
  });
  const scaled = new ResizeObserver(all => all.forEach(({ target }) => { const page = target.firstElementChild; page.style.scale = target.clientWidth / page.dataset.scaled; }));
  $$('[data-scaled]').forEach(page => scaled.observe(page.parentElement));

  document.addEventListener('change', e => { const set = e.target.closest?.('[data-turns-to]'); if (set) $$('[data-turn]', set.closest('[data-turns]')).forEach((page, at) => { page.hidden = $$('input', set)[at] !== e.target; }); });
  $$('.pg-tell[data-tells]').forEach(says => {
    const phone = says.previousElementSibling, pages = $$('[data-turn]', phone);
    const tell = () => {
      const page = pages.find(each => !each.hidden), first = $('[data-first]', page), high = Math.round($('.piu-pagehead', page).getBoundingClientRect().height); if (!high) return;
      says.innerHTML = `<b>${high} px</b> of heading, and the first ${first.dataset.first} <b>${Math.round(first.getBoundingClientRect().top - phone.getBoundingClientRect().top + phone.scrollTop)} px</b> down`;
    };
    const sizes = onNextFrame(tell); pages.forEach(page => sizes.observe(page)); pages.forEach(page => new MutationObserver(() => { phone.scrollTop = 0; }).observe(page, { attributes: true, attributeFilter: ['hidden'] }));
  });
  const LONGEST_BACK = 400 * 864e5, LONGEST_AHEAD = 60 * 864e5, LEAST = 2e4;
  const farFrom = x => x ? Math.sign(x) * LEAST * ((x < 0 ? LONGEST_BACK : LONGEST_AHEAD) / LEAST) ** (Math.abs(x) / 100) : -LEAST;
  $$('[data-when]').forEach(when => {
    const knob = $('input', when), track = $('.track', when), words = { ago: 'just now', left: '{0}\u00a0left' }; track.prepend(document.createElement('i'));
    const pull = () => {
      const at = new Date(Date.now() + farFrom(+knob.value)).toISOString(), as = +knob.value > 0 ? 'left' : 'ago', x = (+knob.value + 100) / 200;
      $$('time', when).forEach(time => { if (time.dataset.as !== 'date-time') Object.assign(time.dataset, { as, words: words[as] }); time.dateTime = at; });
      track.style.setProperty('--from', Math.min(x, .5)); track.style.setProperty('--to', Math.max(x, .5)); setTimeout(() => knob.setAttribute('aria-valuetext', $('time', when).textContent));
    };
    knob.addEventListener('input', () => setTimeout(pull)); pull();
  });
  const px = v => `${v.toFixed(2)}px`, num = s => Number.parseFloat(s) || 0;
  const linesOf = rects => {
    const rows = [];
    for (const r of rects) { const row = rows.at(-1); if (row && r.y < row.bottom - 2) { row.kids.push(r); row.bottom = Math.max(row.bottom, r.y + r.h); row.top = Math.min(row.top, r.y); } else rows.push({ top: r.y, bottom: r.y + r.h, kids: [r] }); }
    return rows;
  };
  const GAPS_OF = { page: '.piu-page>.in', stack: '.piu-stack', row: '.piu-row', grid: '.piu-grid', split: '.piu-split', rail: '.piu-rail' }, PAGES = { Phone: 390, Tablet: 760, Desktop: 1280 };
  $$('[data-every-gap]').forEach(ray => {
    const scene = $('.pg-scene', ray), sheet = $('.pg-sheet', ray), gaps = $('.pg-gaps', ray), whole = $$('[data-whole]', ray), shows = $('[data-shows] input', ray), widths = $$('.top input[type=radio]', ray);
    let wide = 0, only = '', all = false, k = 1;
    const bandsOf = (box, kind, at) => {
      const cs = getComputedStyle(box), b = at(box);
      if (kind === 'page') { const l = num(cs.paddingLeft), t = num(cs.paddingTop), f = num(cs.paddingBottom), x = b.x + l * k, w = b.w - 2 * l * k; return [{ x: b.x, y: b.y, w: l * k, h: b.h }, { x: b.x + b.w - l * k, y: b.y, w: l * k, h: b.h }, { x, y: b.y, w, h: t * k, n: t, at: .2 }, { x, y: b.y + b.h - f * k, w, h: f * k, n: f, at: .2, too: true }]; }
      const gx = num(cs.columnGap), gy = num(cs.rowGap), rows = linesOf([...box.children].map(part => at(part)).filter(r => r.w && r.h)), out = [];
      rows.forEach((row, i) => {
        if (i) out.push({ x: b.x, y: rows[i - 1].bottom, w: b.w, h: row.top - rows[i - 1].bottom, n: gy });
        row.kids.slice(1).forEach(r => { const x = r.x - gx * k; if (x >= b.x && x + gx * k <= b.x + b.w) out.push({ x, y: row.top, w: gx * k, h: row.bottom - row.top, n: gx }); });
      });
      return out;
    };
    const draw = () => {
      const o = gaps.getBoundingClientRect(), at = e => { const r = e.getBoundingClientRect(); return { x: r.left - o.left, y: r.top - o.top, w: r.width, h: r.height }; }; let bands = '', labels = '';
      if (shows.checked) for (const [kind, sel] of Object.entries(GAPS_OF)) if (!only || only === kind) for (const box of $$(sel, sheet)) {
        const got = bandsOf(box, kind, at).filter(g => g.w > .5 && g.h > .5), first = got.find(g => g.n);
        bands += got.map(g => `<i style="left:${px(g.x)};top:${px(g.y)};width:${px(g.w)};height:${px(g.h)}"></i>`).join('');
        for (const g of [first, ...got.filter(g => g.too)]) if (g) labels += `<b style="left:${px(g.x + g.w * (g.at || .5))};top:${px(g.w > g.h ? g.y + g.h / 2 : kind === 'grid' && got.some(o => o.w > o.h) ? g.y + g.h + g.w / 2 : g.y)}">${g.n}</b>`;
      }
      gaps.innerHTML = bands + labels;
    };
    const more = () => scene.toggleAttribute('data-pg-more', scene.scrollTop + scene.clientHeight < scene.scrollHeight - 2);
    const fit = () => {
      const has = scene.clientWidth; if (!has) return;
      if (!wide) { const at = has < 480 ? 'Phone' : 'Desktop'; wide = PAGES[at]; widths.find(r => r.value === at).checked = true; }
      const high = w => { sheet.style.width = `${w}px`; return sheet.offsetHeight * Math.min(1, has / w); };
      const least = has < 480 ? 480 : high(1280), h = high(wide); k = Math.min(1, has / wide);
      sheet.style.transform = `translateX(${px(Math.max(0, (has - wide * k) / 2))}) scale(${k})`; scene.firstElementChild.style.height = px(h);
      const cut = h > least + 8; scene.style.height = px(cut && !all ? least : h); whole.forEach(b => { b.hidden = !cut || (b.dataset.whole === 'true') === all; }); if (!cut || all) scene.scrollTop = 0; more(); draw();
    };
    const find = () => { const b = only && $('b', gaps); if (!b || all) return; const y = num(b.style.top), from = scene.scrollTop, high = scene.clientHeight; if (y > from + 4 && y < from + high - 72) return; scene.scrollTo({ top: Math.max(0, Math.min(y - 120, scene.scrollHeight - high)), behavior: PIU.calm() ? 'auto' : 'smooth' }); };
    scene.addEventListener('scroll', more); shows.addEventListener('change', draw);
    widths.forEach(r => r.addEventListener('change', () => { wide = PAGES[r.value]; scene.scrollTop = 0; fit(); find(); }));
    whole.forEach(b => b.addEventListener('click', () => { all = !all; fit(); const other = whole.find(o => o !== b); other.focus({ preventScroll: true }); if (!all) other.scrollIntoView({ block: 'nearest' }); }));
    $('.pg-kinds', ray).addEventListener('click', e => { const b = e.target.closest('[data-pg-kind]'); if (!b) return; only = only === b.dataset.pgKind ? '' : b.dataset.pgKind; $$('[data-pg-kind]', ray).forEach(x => x.setAttribute('aria-pressed', x.dataset.pgKind === only)); shows.checked = true; draw(); find(); });
    onNextFrame(fit).observe(scene); onNextFrame(() => { if (Math.abs(sheet.offsetHeight * k - num(scene.firstElementChild.style.height)) > 1) fit(); }).observe(sheet); onView(fit);
  });
  const SAYS = {
    lines: b => { const c = linesOf([...b.children].map(e => { const r = e.getBoundingClientRect(); return { y: r.top, h: r.height }; })).length; return `${c} ${c === 1 ? 'line' : 'lines'}`; },
    across: b => `${getComputedStyle(b).gridTemplateColumns.split(' ').length} across`
  };
  $$('[data-bench]').forEach(el => {
    const room = $('.room', el), box = $('.box', el), edge = $('.edge', el), said = $('.said', el), number = $('.num', el), its = $$('[data-it]', el), picks = $$('.top input[type=radio]', el).filter(r => r.value === 'All' || +r.value), MIN = +el.dataset.min, CAP = +el.dataset.cap || 0;
    let w = 0, full = true, held = null, run = 0;
    const space = () => room.clientWidth;
    const show = () => {
      const s = space(); if (!s) return; if (full) w = s; w = Math.max(MIN, Math.min(s, w)); const now = Math.round(w);
      box.style.width = px(w); box.style.height = '';
      const high = box.offsetHeight, cap = CAP * num(getComputedStyle(root).fontSize), cut = cap && high > cap + 2; room.style.height = px(cut ? cap : high); if (cut) box.style.height = px(cap);
      box.toggleAttribute('data-pg-more', !!cut); edge.style.left = px(w); number.textContent = now; number.style.left = px(Math.min(edge.offsetLeft + edge.offsetWidth / 2, el.clientWidth - number.offsetWidth / 2)); said.textContent = SAYS[el.dataset.bench](its.find(x => !x.hidden));
      edge.setAttribute('aria-valuemax', Math.round(s)); edge.setAttribute('aria-valuenow', now); edge.setAttribute('aria-valuetext', `${now} wide. ${said.textContent}.`);
      picks.forEach(r => { r.checked = r.value === 'All' ? full : +r.value === now && !full; r.closest('label').style.display = +r.value >= Math.round(s) ? 'none' : ''; });
    };
    const go = (to, isWhole) => {
      cancelAnimationFrame(run); const from = w, t0 = performance.now(), end = () => { w = to; full = isWhole; show(); }; full = false; if (PIU.calm()) { end(); return; }
      const tick = t => { const x = Math.min(1, Math.max(0, (t - t0) / 220)), e = 1 - (1 - x) ** 3; if (x >= 1) { end(); return; } w = from + (to - from) * e; show(); run = requestAnimationFrame(tick); }; run = requestAnimationFrame(tick);
    };
    edge.addEventListener('pointerdown', e => { if (e.button) return; e.preventDefault(); cancelAnimationFrame(run); edge.setPointerCapture(e.pointerId); held = w - e.clientX; edge.focus({ preventScroll: true, focusVisible: false }); });
    edge.addEventListener('pointermove', e => { if (held === null) return; w = held + e.clientX; full = w >= space() - 1; show(); });
    for (const up of ['pointerup', 'pointercancel']) edge.addEventListener(up, () => { held = null; });
    edge.addEventListener('keydown', e => { const to = { ArrowLeft: w - 10, ArrowDown: w - 10, ArrowRight: w + 10, ArrowUp: w + 10, PageDown: w - 100, PageUp: w + 100, Home: MIN, End: space() }[e.key]; if (to === undefined) return; e.preventDefault(); w = e.key === 'End' ? to : Math.round(to / 10) * 10; full = w >= space(); show(); });
    picks.forEach(r => r.addEventListener('change', () => go(r.value === 'All' ? space() : Math.min(+r.value, space()), r.value === 'All')));
    $$('[data-shows-it] input', el).forEach((r, at) => r.addEventListener('change', () => { its.forEach((g, i) => { g.hidden = i !== at; }); show(); }));
    onNextFrame(show).observe(el); onView(show);
  });

  const pen = Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d', { willReadFrequently: true });
  const light = colors => {
    pen.fillStyle = 'black'; pen.fillRect(0, 0, 1, 1); for (const c of colors) { pen.fillStyle = c; pen.fillRect(0, 0, 1, 1); }
    const [r, g, b] = [...pen.getImageData(0, 0, 1, 1).data].map(v => v / 255 <= .04045 ? v / 255 / 12.92 : ((v / 255 + .055) / 1.055) ** 2.4); return .2126 * r + .7152 * g + .0722 * b;
  };
  const measure = () => $$('[data-contrast]').forEach(out => {
    const words = out.previousElementSibling, under = []; for (let e = words; e; e = e.parentElement) under.unshift(getComputedStyle(e).backgroundColor);
    const both = [light(under), light([...under, getComputedStyle(words).color])]; out.textContent = ((Math.max(...both) + .05) / (Math.min(...both) + .05)).toFixed(1);
  });
  measure(); new MutationObserver(measure).observe(root, { attributes: true, attributeFilter: ['data-mix'] });

  $$('[data-left] time[data-words]').forEach(time => { time.dataset.words = time.closest('[data-left]').dataset.left; });

  $$('.piu-notice[data-remember]').forEach(notice => {
    const back = $('template[data-again]').content.firstElementChild.cloneNode(true), press = $('button', back), shows = () => { back.hidden = !notice.hidden; if (!back.hidden && document.activeElement === notice.parentElement) press.focus({ preventScroll: true }); };
    press.addEventListener('click', () => { PIU.keep(notice.dataset.remember, null); notice.hidden = false; $('[data-remove]', notice).focus({ preventScroll: true }); });
    notice.after(back); shows(); new MutationObserver(shows).observe(notice, { attributes: true, attributeFilter: ['hidden'] });
  });

  const holdStill = () => {
    const KINDS = [[':hover', 'hover'], [':active', 'active'], [':focus-visible', 'focus'], [':focus-within', 'focus']], out = [];
    const held = selector => KINDS.filter(([pseudo]) => selector.includes(pseudo)).flatMap(([pseudo, kind]) => {
      const mark = `[data-force~=${kind}]`, within = new RegExp(`:has\\((?:[^()]|\\([^()]*\\))*${pseudo}(?:[^()]|\\([^()]*\\))*\\)`, 'g');
      const first = /^((?:[^\s>+~(]|\((?:[^()]|\([^()]*\))*\))+)([\s>+~].*)$/.exec(selector);
      return [selector.replace(within, mark).split(pseudo).join(mark), ...first?.[2].includes(pseudo) ? [first[1] + mark + first[2].replace(within, '').split(pseudo).join('')] : []];
    });
    const split = text => { const all = ['']; let deep = 0; for (const c of text) { if (c === '(') deep++; if (c === ')') deep--; if (c === ',' && !deep) all.push(''); else all[all.length - 1] += c; } return all.map(s => s.trim()); };
    const walk = (rules, wrap) => {
      for (const rule of rules) {
        if (rule.selectorText) { if (/:(hover|active|focus-visible|focus-within)/.test(rule.selectorText)) for (const s of split(rule.selectorText).flatMap(held)) out.push(wrap(`${s}{${rule.style.cssText}}`)); }
        else if (rule.cssRules && rule.conditionText !== undefined) walk(rule.cssRules, /hover/.test(rule.conditionText) ? wrap : x => wrap(`@${rule instanceof CSSMediaRule ? 'media' : rule instanceof CSSContainerRule ? 'container' : 'supports'} ${rule.conditionText}{${x}}`));
      }
    };
    for (const sheet of document.styleSheets) if (sheet.href?.includes('/_content/ScoreTracker.Components/')) walk(sheet.cssRules, x => x);
    document.head.append(Object.assign(document.createElement('style'), { textContent: out.join('\n') }));
  };
  $$('[data-unfolded] .old').forEach(row => { row.hidden = false; row.disabled = false; }); $$('[data-unfolded] [data-more]').forEach(by => by.setAttribute('aria-expanded', 'true'));
  document.addEventListener('change', e => { if (e.target.closest?.('[data-sets-mix]')) $$('[data-set-mix]').find(by => by.value === e.target.value)?.click(); });
  $$('[data-grips]').forEach(box => { $('.track', box).dataset.held = ''; $('[data-thumb=to]', box).dataset.lit = ''; });
  $$('[data-list-open] > .piu-field > .piu-box').forEach(box => { box.dataset.open = ''; });
  $$('[data-held-part]').forEach(el => { $(el.dataset.heldPart, el).dataset.force = el.dataset.held; });
  $$('.piu-statbox[data-force]').forEach(box => { $('.piu-stat', box).dataset.force = box.dataset.force; });
  PIU.arrives(':is([data-force=done] [data-copy], [data-copy][data-force=done])', async button => { await document.fonts.ready; const label = $('.label', button); button.style.minWidth = getComputedStyle(button).width; button.dataset.done = 'yes'; if (label) label.textContent = button.dataset.said; });
  PIU.arrives('.piu-confirm:is([data-force=asking], [data-force=busy], [data-force=failed])', question => {
    const { force } = question.dataset, yes = $('[data-yes]', question); PIU.asks(question, true); if (force === 'failed') $('.ask', question).dataset.failed = '';
    if (force === 'busy') { PIU.working(yes, true); $('[data-no]', question).disabled = true; }
  });
  PIU.arrives('.piu-video:is([data-force=loading], [data-force=offline])', video => {
    if (video.dataset.force === 'offline') { $(':scope > .line', video).hidden = false; return; }
    $('.reel', video).dataset.state = 'loading'; $('.start', video).setAttribute('aria-busy', 'true');
  });
  $$('[data-line-at]').forEach(box => { const line = $('.bars', box), now = $('.now', line); now.hidden = false; now.style.left = `${100 * box.dataset.lineAt / line.dataset.long}%`; });
  PIU.arrives('.live:not([inert]) [data-begins-by]', box => $(box.dataset.beginsBy, box)?.click());
  PIU.arrives('.live:not([inert])', live => { const box = live.closest('[data-asks-at]'); if (box) PIU.asks($$('.piu-confirm', live)[box.dataset.asksAt]); });
  $$('[data-card]').forEach(place => {
    const still = $('#components-reconnect-modal').cloneNode(true); for (const name of ['id', 'popover', 'role']) still.removeAttribute(name); $$('[id]', still).forEach(number => { number.textContent = number.id.endsWith('attempt') ? place.dataset.attempt : 12; number.removeAttribute('id'); });
    Object.assign(still.dataset, { state: place.dataset.card, inline: '' }); if (place.dataset.typed !== undefined) still.dataset.typed = ''; place.replaceWith(still);
  });
  $$('[data-box-of]').forEach(place => { const box = PIU.handBox($(place.dataset.boxOf)); box.dataset.inline = ''; box.removeAttribute('popover'); place.replaceWith(box); });
  addEventListener('click', e => { const b = e.target.closest?.('[data-refuses]'); if (!b) return; e.stopPropagation(); PIU.byHand(b); }, true);
  $$('[data-counts-pictures]').forEach(line => {
    const box = line.previousElementSibling, came = new Set(), count = picture => { if (picture.naturalWidth) came.add(picture); $('b', line).textContent = came.size; };
    box.addEventListener('load', e => count(e.target), true); $$('img', box).forEach(count);
  });
  const holdLost = picture => { if (picture.matches?.('[src$="#gone"], [data-force~=lost], [data-force~=lost] *')) picture.dataset.lost = ''; };
  document.addEventListener('load', e => holdLost(e.target), true); $$('img').forEach(holdLost);
  if ($('[data-force]')) { if (document.readyState === 'complete') holdStill(); else addEventListener('load', holdStill); }

  const sizes = new ResizeObserver(all => all.forEach(({ target: i }) => {
    const box = i.parentElement; i.style.scale = Math.min(1, (box.clientWidth - 24) / i.offsetWidth, (box.clientHeight - 20) / i.offsetHeight); box.dataset.ready = '';
  }));
  $$('.gal-in').forEach(i => sizes.observe(i));

  const dlg = $('#find'), box = $('#find-box'), list = $('#find-list'); let hits = [], at = 0;
  const pages = $$('.nav-link:not(.nav-back)', nav).map(a => ({ href: a.getAttribute('href'), title: a.textContent.trim(), of: a.dataset.of, names: a.dataset.names.toLowerCase(), about: `${a.dataset.about} ${a.dataset.of}`.toLowerCase() }));
  const score = (p, q) => {
    const t = p.title.toLowerCase(); if (t === q) return 100; if (t.startsWith(q)) return 80; if (t.includes(q)) return 60;
    const own = p.names.split(/\s+/).indexOf(q); if (own >= 0) return 58 - Math.min(own, 27);
    return q.split(/\s+/).every(w => `${t} ${p.names} ${p.about}`.includes(w)) ? 30 : 0;
  };
  const paint = () => {
    list.innerHTML = hits.length ? hits.map((p, i) => `<a href="${p.href}" role="option" aria-selected="${i === at}"><b>${esc(p.title)}</b><span>${esc(p.of)}</span></a>`).join('') : '<p>Nothing by that name.</p>';
    $('[aria-selected="true"]', list)?.scrollIntoView({ block: 'nearest' });
  };
  const find = () => { const q = box.value.trim().toLowerCase(); hits = q ? pages.map(p => [score(p, q), p]).filter(x => x[0]).sort((a, b) => b[0] - a[0]).slice(0, 12).map(x => x[1]) : pages.slice(0, 1); at = 0; paint(); };
  const openFind = () => { dlg.showModal(); box.value = ''; find(); box.focus(); };
  $('#find-btn').onclick = openFind; box.oninput = find;
  dlg.addEventListener('click', e => { if (e.target === dlg) dlg.close(); });
  box.onkeydown = e => {
    const by = { ArrowDown: 1, ArrowUp: -1 }[e.key]; if (by) { at = Math.max(0, Math.min(at + by, hits.length - 1)); paint(); e.preventDefault(); }
    if (e.key === 'Enter' && hits[at]) { e.preventDefault(); location.href = hits[at].href; }
  };
  addEventListener('keydown', e => {
    const f = document.activeElement, typing = /INPUT|TEXTAREA|SELECT/.test(f?.tagName) || f?.isContentEditable;
    if ((e.key !== '/' || typing) && !(e.key.toLowerCase() === 'k' && (e.metaKey || e.ctrlKey) && !e.defaultPrevented)) return;
    e.preventDefault(); if (!dlg.open) openFind();
  });
})();
