(() => {
  const OPEN = '.piu-board .open[aria-controls]', FIND = '.piu-boardbox > .top input[type=search]', LIT = 1500, BOARDS = '.piu-boardbox';
  const turn = (by, open) => { by.setAttribute('aria-expanded', String(open)); const more = document.getElementById(by.getAttribute('aria-controls')); if (more) more.hidden = !open; };
  document.addEventListener('click', e => {
    const by = e.target.closest?.(OPEN); if (!by) return; const open = by.getAttribute('aria-expanded') !== 'true';
    for (const other of by.closest('.piu-board').querySelectorAll('.open[aria-expanded=true]')) if (other !== by) turn(other, false); turn(by, open);
  });

  const light = row => {
    row.style.position = 'static'; row.scrollIntoView({ block: 'center', behavior: 'instant' }); row.style.position = '';
    row.dataset.lit = ''; setTimeout(() => { row.removeAttribute('data-lit'); }, LIT); (row.querySelector('.open') ?? row.querySelector('a.piu-player'))?.focus({ preventScroll: true });
  };
  const seek = ({ board, who }) => PIU.goTo(() => {
    const rows = [...document.querySelectorAll(BOARDS)[board]?.querySelectorAll('.piu-board > .row:not(.pinned):not(:has(.go))') ?? []];
    return rows.find(row => who === null ? row.matches('[data-mark=you]') : row.querySelector('.piu-player > .name')?.textContent === who);
  }, light);
  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-board .go'); if (!by || !PIU.isPlain(e)) return;
    const way = { board: [...document.querySelectorAll(BOARDS)].indexOf(by.closest(BOARDS)), who: by.closest('.pinned') ? null : by.dataset.wayTo }; if (by.matches('a')) PIU.carry(way); seek(way);
  });
  if (PIU.carried?.board >= 0) seek(PIU.carried);

  document.addEventListener('keydown', e => {
    const box = e.target.closest?.(FIND); if (!box || e.key !== 'Enter' || e.keyCode === 229) return;
    e.preventDefault(); const board = box.closest(BOARDS), words = box.value.trim(); if (words) PIU.goTo(() => board.dataset.found === words ? board.querySelector('.piu-board .go') : null, go => go.click());
  });
})();
(() => {
  const BESIDE = '.lies:not([data-pos=now])', EASE = 'cubic-bezier(.2,.8,.2,1)', FURTHEST = 400;
  const all = (what, within) => [...within.querySelectorAll(what)], has = (whose, group) => whose.split(' ').includes(group), topOf = row => row.getBoundingClientRect().top;
  const rowsOf = page => all('.piu-openboard .piu-board > .row:not([hidden])', page).filter(row => !row.closest(BESIDE));
  const closeUp = (page, was) => {
    for (const foot of all('.piu-openboard > .after', page).filter(foot => !foot.closest(BESIDE))) foot.animate([{ opacity: 0 }, { opacity: 0, offset: .55 }, { opacity: 1 }], 320);
    for (const [row, by] of rowsOf(page).map(row => [row, was.has(row) ? was.get(row) - topOf(row) : null])) {
      if (by === null) row.animate([{ opacity: 0 }, { opacity: 1 }], 220);
      else if (Math.abs(by) > 1) row.animate([{ translate: `0 ${Math.max(-FURTHEST, Math.min(FURTHEST, by))}px` }, { translate: '0 0' }], { duration: 260, easing: EASE });
    }
  };
  PIU.narrow = (page, group) => {
    const was = new Map(PIU.calm() ? [] : rowsOf(page).map(row => [row, topOf(row)]));
    for (const part of all('[data-narrowed]', page)) part.dataset.narrowed = group;
    for (const part of all('[data-whose]', page)) { const isOut = !has(part.dataset.whose, group); if (part.hidden !== isOut) part.hidden = isOut; }
    for (const part of [page, ...all('[data-looks]', page)]) {
      const [, looks] = JSON.parse(part.dataset.looks ?? '[]').find(([whose]) => has(whose, group)) ?? [];
      for (const [name, value] of Object.entries(looks ?? {})) if (value === null) part.removeAttribute(name); else if (part.getAttribute(name) !== value) part.setAttribute(name, value);
    }
    if (!PIU.calm()) closeUp(page, was);
  };
})();
(() => {
  const BOX = 'form.piu-commentbox', ASKED = `:is(${BOX}, .piu-commentrules, .piu-comment .report)`, UNCHECKED = '.piu-comment a[data-unchecked]', LEAVE = '.piu-comment .leave', LIT = 1700, A_LINE = .7;
  const $ = (what, within) => within.querySelector(what), near = (e, what) => e.target.closest?.(what) ?? null, came = new WeakSet(), openers = new WeakMap(); let pressed = null, left = null;
  const isLost = () => { const at = document.activeElement; return !at || at.matches('body, dialog'); }, show = (el, block = 'nearest') => el.scrollIntoView({ block, behavior: PIU.calm() ? 'instant' : 'smooth' });

  const toTheEnd = box => { box.focus({ preventScroll: true }); if (box.matches('textarea')) box.setSelectionRange(box.value.length, box.value.length); };

  const weigh = form => {
    const words = $('textarea', form).value, send = $('[data-send]', form), isReady = words.trim() !== '' && words.length <= +$('.count', form).dataset.left;
    if (isReady) send.removeAttribute('aria-disabled'); else send.setAttribute('aria-disabled', 'true');
  };
  PIU.arrives(BOX, weigh);
  for (const type of ['input', 'change']) document.addEventListener(type, e => { const form = near(e, BOX); if (form) weigh(form); });
  document.addEventListener('focusin', e => { const form = near(e, `${BOX} textarea`)?.form; if (form) form.dataset.open = ''; });
  document.addEventListener('keydown', e => { const box = e.key === 'Enter' && (e.ctrlKey || e.metaKey) && near(e, `${BOX} textarea`); if (box) { e.preventDefault(); $('[data-send]', box.form).click(); } });

  const goOnWriting = rules => { const box = rules.closest('.room')?.querySelector(`${BOX} textarea`); if (box) PIU.goTo(() => !rules.isConnected && box.checkVisibility() && box, () => { if (isLost()) { toTheEnd(box); show(box.form); } }); };
  const goBack = form => { const by = openers.get(form); if (by) PIU.goTo(() => !form.isConnected && by.checkVisibility() && by, () => { if (isLost()) by.focus({ preventScroll: true }); }); };
  addEventListener('submit', e => {
    const form = e.target; if (!form.matches?.(ASKED)) return; e.preventDefault(); const send = $('[type=submit]', form);
    if (!send.matches('[aria-disabled=true], [aria-busy=true]')) { if (form.matches('.piu-commentrules')) goOnWriting(form); else goBack(form); return; }
    e.stopImmediatePropagation(); if (!send.matches('[aria-busy=true]')) $('textarea', form)?.focus();
  }, true);
  document.addEventListener('click', e => {
    const by = near(e, 'button'), menu = by?.closest('.piu-menu'); if (!by) return; if (e.isTrusted) pressed = menu ? PIU.openerOf(menu) : by;
    if (by.matches('[data-cancel], .piu-commentrules [type=button]')) goBack(by.form); if (by.matches('[data-reply]')) $(':scope > form textarea', by.closest('.piu-comment'))?.focus();
    if (by.matches('.piu-comment [data-all]')) { by.hidden = true; by.parentElement.dataset.whole = ''; by.previousElementSibling.focus({ preventScroll: true }); }
  }, true);
  PIU.arrives(`${ASKED}[data-focus]`, form => {
    if (!pressed) return; const to = $('textarea, .title, input', form); openers.set(form, openers.get(pressed.closest('.piu-commentrules')) ?? pressed); toTheEnd(to); show(form);
  });
  PIU.arrives('[data-takes-focus]', el => { if (isLost() || document.activeElement.contains(el)) el.focus({ preventScroll: true }); });

  const close = () => { for (const each of document.querySelectorAll(`${LEAVE}:not([hidden])`)) each.hidden = true; };
  const ask = e => {
    const link = near(e, UNCHECKED); if (!link || e.button > 1) return; e.preventDefault(); close(); const box = $(':scope > .leave', link.closest('.say')); left = link;
    $('.to', box).textContent = link.hostname; $('[data-go]', box).href = link.href; box.hidden = false; if (e.isTrusted) { $('[data-stay]', box).focus({ preventScroll: true }); show(box); }
  };
  const stay = () => { close(); left?.focus({ preventScroll: true }); };
  for (const type of ['click', 'auxclick']) document.addEventListener(type, ask, true);
  document.addEventListener('click', e => { if (near(e, `${LEAVE} [data-stay]`)) stay(); else if (near(e, `${LEAVE} [data-go]`)) close(); });
  addEventListener('keydown', e => { if (e.key !== 'Escape' || !near(e, LEAVE)) return; e.preventDefault(); e.stopImmediatePropagation(); stay(); }, true);

  const once = (what, tell) => PIU.arrives(what, el => { if (came.has(el)) return; came.add(el); tell(el); });
  once('.piu-comment[data-new]', c => {
    c.dataset.lit = ''; setTimeout(() => c.removeAttribute('data-lit'), LIT); if (!isLost() && !document.activeElement.closest(`${BOX}:has([aria-busy=true])`)) return;
    c.focus({ preventScroll: true }); show(c);
  });
  const roofOf = el => { for (let at = el.parentElement; at && at !== document.body; at = at.parentElement) if (/auto|scroll/.test(getComputedStyle(at).overflowY) && at.scrollHeight > at.clientHeight + 1) return at; return null; };
  const places = new ResizeObserver(seen => requestAnimationFrame(() => seen.forEach(({ target: c }) => {
    if (!c.offsetHeight) return; places.unobserve(c); const roof = roofOf(c); if (!roof) { c.scrollIntoView({ block: 'center' }); return; }
    const at = c.getBoundingClientRect(), room = roof.getBoundingClientRect(); roof.scrollTop += at.top - room.top - Math.max(0, (room.height - at.height) / 2);
  })));
  once('[data-came-for]', mark => places.observe(mark.closest('.piu-comment')));
  const cuts = new ResizeObserver(seen => requestAnimationFrame(() => seen.forEach(({ target: cut }) => { const all = cut.nextElementSibling; if (all) all.hidden = cut.scrollHeight - cut.clientHeight < parseFloat(getComputedStyle(cut).lineHeight) * A_LINE; })));
  PIU.arrives('.piu-comment .cut', cut => cuts.observe(cut));
})();
