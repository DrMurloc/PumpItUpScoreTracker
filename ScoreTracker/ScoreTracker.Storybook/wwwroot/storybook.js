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

  main.addEventListener('click', e => { const a = e.target.closest('a[href="#"], a[href^="/Chart/"]'); if (!a) return; e.preventDefault(); const box = a.dataset.opens && document.getElementById(a.dataset.opens); if (box && !box.closest('[inert]')) box.showModal(); });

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

  $$('[data-drawn] [popover]').forEach(box => {
    const by = $(`[popovertarget="${box.id}"]`); box.removeAttribute('popover'); box.dataset.inline = ''; if (box.closest('.ex-phone, [data-drawn=sheet]')) box.dataset.sheet = ''; if (!by) return; by.removeAttribute('popovertarget'); by.dataset.opened = '';
    if (by.closest('.piu-chart')) by.closest('.pg-scene, [data-drawn=sheet]').append(box);
    const scene = by.closest('.pg-scene'); if (!scene) return;
    const hang = () => {
      box.style.left = box.style.top = '0'; const o = box.getBoundingClientRect(), at = PIU.spotOf(by), room = scene.getBoundingClientRect(), top = at.bottom - room.top + 6;
      box.style.left = `${Math.max(0, Math.min(at.left - room.left, room.width - o.width))}px`; box.style.top = `${top}px`; scene.style.minHeight = `${top + o.height}px`;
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
  PIU.arrives('[data-shows-its-end] textarea', box => { box.scrollTop = box.scrollHeight; });
  const toFirstWrong = form => $('.piu-field[data-error] input', form)?.focus(); let saved = null;
  document.addEventListener('focusin', e => e.target.closest('[data-form]')?.querySelector('[data-force=focus]')?.removeAttribute('data-force'));
  document.addEventListener('click', e => { if (!e.target.closest('[data-form] > .foot .piu-btn')) return; saved = e.target.closest('[data-form]'); toFirstWrong(saved); });
  PIU.arrives('[data-form] .piu-field > .error', error => { if (!saved?.contains(error)) return; toFirstWrong(saved); saved = null; });

  const scaled = new ResizeObserver(all => all.forEach(({ target }) => { const page = target.firstElementChild; page.style.scale = target.clientWidth / page.dataset.scaled; }));
  $$('[data-scaled]').forEach(page => scaled.observe(page.parentElement));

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
  $$('[data-held-part]').forEach(el => { $(el.dataset.heldPart, el).dataset.force = el.dataset.held; });
  $$('.piu-statbox[data-force]').forEach(box => { $('.piu-stat', box).dataset.force = box.dataset.force; });
  PIU.arrives(':is([data-force=done] [data-copy], [data-copy][data-force=done])', async button => { await document.fonts.ready; const label = $('.label', button); button.style.minWidth = getComputedStyle(button).width; button.dataset.done = 'yes'; if (label) label.textContent = button.dataset.said; });
  PIU.arrives('.piu-confirm:is([data-force=asking], [data-force=busy], [data-force=failed])', question => {
    const { force } = question.dataset, yes = $('[data-yes]', question); PIU.asks(question, true); if (force === 'failed') $('.ask', question).dataset.failed = '';
    if (force === 'busy') { PIU.working(yes, true); $('[data-no]', question).disabled = true; }
  });
  PIU.arrives('.live:not([inert])', live => { const box = live.closest('[data-asks-at]'); if (box) PIU.asks($$('.piu-confirm', live)[box.dataset.asksAt]); });
  $$('[data-card]').forEach(place => {
    const still = $('#components-reconnect-modal').cloneNode(true); for (const name of ['id', 'popover', 'role']) still.removeAttribute(name); $$('[id]', still).forEach((number, at) => { number.removeAttribute('id'); number.textContent = [place.dataset.attempt, 12][at]; });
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
