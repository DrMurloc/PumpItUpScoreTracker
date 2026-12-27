(() => {
  const root = document.documentElement, CARD = '#components-reconnect-modal.piu-reconnect', ACTS = ':is(button, select, input:is([type=checkbox], [type=radio], [type=range], [type=file])):is([class*="piu-"], [class*="piu-"] *)';
  const HERE = '[command], [popovertarget], [data-copy], [data-share], [data-local], [data-local] *, [role=tab], [aria-busy=true], :disabled', LEAVES = 'a[href]:not([href^="#"], [target=_blank])';
  const SECRET = '[autocomplete*=password], .piu-box:has(> [data-reveal]) > *', TYPED = `:is(textarea, input:is(:not([type]), [type=text], [type=url], [type=number])):not(${SECRET})`, TELLS_ITSELF = '[data-heard]';
  const A_MOMENT = 500, all = (what, within = document) => [...within.querySelectorAll(what)]; let card = null;
  const isThere = (el, name) => !el.hasAttribute(name) || document.getElementById(el.getAttribute(name)) !== null;
  const isHere = el => el.matches(HERE) && isThere(el, 'popovertarget') && (!el.matches('[role=tab]') || isThere(el, 'aria-controls'));

  const quiet = el => {
    if (el.dataset.waits !== undefined || isHere(el)) return;
    el.dataset.waits = el.getAttribute('aria-disabled') || ''; el.setAttribute('aria-disabled', 'true');
    const words = el.matches('.piu-btn[data-kind=primary]') && document.querySelector('template[data-waiting]');
    if (words) el.append(...[...words.content.cloneNode(true).children].map(x => { x.dataset.lineMark = ''; return x; }));
  };
  const wake = el => {
    if (el.closest('[data-offline]')) return;
    if (el.dataset.waits) el.setAttribute('aria-disabled', el.dataset.waits); else el.removeAttribute('aria-disabled'); el.removeAttribute('data-waits');
    el.querySelectorAll(':scope > [data-line-mark]').forEach(x => x.remove());
  };
  const missed = new Set(), wrote = new Set(); let isQuiet = true, soon = 0;
  const hush = () => { clearTimeout(soon); isQuiet = true; all('[data-offline]').forEach(part => all(ACTS, part).forEach(quiet)); };
  const catchUp = () => { for (const field of [...missed]) if (!field.closest('[data-offline]')) { missed.delete(field); if (field.isConnected) for (const type of ['input', 'change']) field.dispatchEvent(new Event(type, { bubbles: true })); } };
  new MutationObserver(() => { all('[data-waits]').forEach(wake); catchUp(); clearTimeout(soon); isQuiet = false; soon = setTimeout(hush, A_MOMENT); }).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-offline'] });
  PIU.arrives(ACTS, el => { if (isQuiet && el.closest('[data-offline]')) quiet(el); });

  document.addEventListener('click', e => {
    const el = e.target.closest?.(navigator.onLine ? ACTS : `${ACTS}, ${LEAVES}`), part = el?.closest('[data-offline]'); if (!part || el.dataset.waits === undefined && isHere(el)) return;
    e.preventDefault(); e.stopImmediatePropagation(); hush(); if (part === root) call();
  }, true);
  document.addEventListener('keydown', e => { if (e.target.matches?.('select[data-waits], input[type=range][data-waits]') && !/^(Tab|Escape|Shift)$/.test(e.key)) e.preventDefault(); }, true);
  document.addEventListener('input', e => { if (!e.isTrusted) return; if (e.target.matches?.(TYPED)) wrote.add(e.target); if (e.target.closest?.('[data-offline]') && !e.target.matches(TELLS_ITSELF)) missed.add(e.target); }, true);

  const SAYS_NOTHING = 2000, SAYS_IT_IS_BACK = 2000, topmost = () => all('dialog:modal').at(-1) ?? document.body;
  let up = false, isAway = false, late = 0, gone = 0, from = null;
  const show = () => {
    const to = topmost(), isUp = card.matches(':popover-open'); if (isUp && card.parentElement === to) return;
    const on = card.contains(document.activeElement) ? document.activeElement : null; if (isUp) card.hidePopover(); to.append(card); card.showPopover(); on?.focus({ preventScroll: true });
  };
  const hide = () => { const had = card.contains(document.activeElement); up = false; if (card.matches(':popover-open')) card.hidePopover(); if (had) from?.focus({ preventScroll: true }); };
  const call = () => { if (!card?.dataset.state) return; card.removeAttribute('data-called'); void card.offsetWidth; card.dataset.called = ''; isAway = false; up = true; show(); };
  const line = state => {
    const wasSilent = card.dataset.late !== undefined && card.dataset.called === undefined, had = card.contains(document.activeElement), isBack = state === 'back', isTrying = state === 'lost' || state === 'trying';
    root.toggleAttribute('data-offline', !isBack); clearTimeout(gone); if (state !== 'trying') { clearTimeout(late); isAway = false; } if (!isBack && !isTrying) queueMicrotask(hush);
    if (isBack && wasSilent) { card.removeAttribute('data-late'); hide(); return; }
    if (state === 'lost') { card.removeAttribute('data-called'); card.dataset.late = ''; late = setTimeout(() => card.removeAttribute('data-late'), SAYS_NOTHING); } else if (!isTrying) card.removeAttribute('data-late');
    if (isBack) gone = setTimeout(hide, SAYS_IT_IS_BACK);
    const words = [...wrote].filter(field => field.isConnected && field.matches(TYPED) && field.value.trim()).map(field => field.value).join('\n'); card.toggleAttribute('data-typed', words !== ''); all('[data-line=copy]', card).forEach(b => { b.dataset.copy = words; });
    card.dataset.state = isTrying ? 'trying' : state; if (!isAway) { up = true; show(); }
    if (had && !document.activeElement?.checkVisibility()) (all('button', card).find(b => b.checkVisibility()) ?? card).focus({ preventScroll: true });
  };

  const TELLS = 'components-reconnect-state-changed', STATES = { show: 'lost', retrying: 'trying', hide: 'back', failed: 'failed', paused: 'paused', rejected: 'ended', 'resume-failed': 'ended', crashed: 'crashed' };
  const tell = state => card.dispatchEvent(new CustomEvent(TELLS, { detail: { state } }));
  document.addEventListener(TELLS, e => { if (e.target === card) line(STATES[e.detail.state]); }, true);
  const again = async () => { tell('retrying'); try { const isBack = await Blazor.reconnect() || await Blazor.resumeCircuit(); if (root.dataset.offline !== undefined) tell(isBack ? 'hide' : 'rejected'); } catch { tell('failed'); } };
  const ANSWERS = { again, resume: () => Blazor.resumeCircuit(), reload: () => location.reload() };
  document.addEventListener('click', e => {
    const b = e.target.closest?.('button'); if (!b || !card?.contains(b)) return;
    if (b.matches('.hide')) { isAway = true; hide(); } else void ANSWERS[b.dataset.line]?.();
  });
  document.addEventListener('focusin', e => { if (card?.contains(e.target) && e.relatedTarget && !card.contains(e.relatedTarget)) from = e.relatedTarget; });
  for (const type of ['toggle', 'close']) document.addEventListener(type, () => { if (up) show(); }, true);
  for (const type of ['online', 'visibilitychange']) addEventListener(type, () => { if (!document.hidden && card?.dataset.state === 'failed') void again(); });
  const stays = new MutationObserver(() => { if (card.isConnected) return; document.body.append(card); if (up) show(); });
  PIU.arrives(CARD, c => { card = c; stays.observe(document, { subtree: true, childList: true }); });
  PIU.arrives('#blazor-error-ui[data-tells]', bar => new MutationObserver(() => { if (bar.style.display === 'block') tell('crashed'); }).observe(bar, { attributes: true, attributeFilter: ['style'] }));
})();
(() => {
  const NOTICE = '.piu-notice[data-remember]', CLOSED = 'closed';
  PIU.arrives(NOTICE, notice => { notice.hidden = PIU.kept(notice.dataset.remember) === CLOSED; });
  document.addEventListener('click', e => {
    const notice = e.target.closest?.('[data-remove]')?.closest(NOTICE); if (!notice) return;
    PIU.keep(notice.dataset.remember, CLOSED); void PIU.closeUp(notice);
  });
})();
(() => {
  const MOST = 3, BEAT = 100, FADES = 240, IS_HEARD_AFTER = 100, JUST_NOW = 5000, up = [], heard = new Set(), phone = matchMedia('(max-width: 699.98px)'); let host = null, beat = 0, last = 0, pressed = null, beside = null;
  const make = (tag, given, ...inside) => { const el = Object.assign(document.createElement(tag), given); el.append(...inside); return el; };
  const art = svg => { const box = document.createElement('template'); box.innerHTML = svg; return box.content; };
  const isLost = () => { const on = document.activeElement; return !on || on === document.body || !on.checkVisibility(); };
  const reader = () => { const on = document.activeElement; return on instanceof HTMLElement && !isLost() && !host.contains(on) ? on : null; };
  const place = () => {
    const on = reader(); if (on) return PIU.standing(on); if (!isLost()) return host.contains(document.activeElement) ? beside : null;
    return pressed && performance.now() - pressed.at < JUST_NOW ? pressed : null;
  };
  addEventListener('click', e => { const by = e.target.closest?.('button'); if (by && !host?.contains(by)) pressed = { ...PIU.standing(by), at: performance.now() }; }, true);
  const clearTheFoot = d => {
    const foot = phone.matches && d.matches('dialog') && d.querySelector(':scope > .foot'), dock = foot ? `calc(${foot.offsetHeight + 4}px + var(--keys, 0px))` : '';
    if (host.style.getPropertyValue('--dock') !== dock) host.style.setProperty('--dock', dock);
  };
  const isIn = (to, { back }) => to.contains(back) && back.checkVisibility();
  const home = isNew => {
    const to = [...document.querySelectorAll('dialog:modal')].at(-1) ?? document.body, isThere = !beside || isIn(to, beside); clearTheFoot(to);
    if (!isThere) { const next = reader() ?? (isLost() ? PIU.goOn(beside) : PIU.placeBy(beside)), at = next && PIU.standing(next); beside = at && isIn(to, at) ? at : null; }
    if (isThere && !isNew && host.parentElement === to && host.matches(':popover-open')) return;
    const on = host.contains(document.activeElement) ? document.activeElement : null; if (host.matches(':popover-open')) host.hidePopover();
    to.append(host); host.showPopover(beside ? { source: beside.back } : undefined); on?.focus({ preventScroll: true });
  };
  const go = each => {
    const at = up.indexOf(each), { el, acts, server } = each; if (at < 0) return; up.splice(at, 1); if (acts.length) server.invokeMethodAsync('Forget', acts).catch(() => { });
    const had = el.contains(document.activeElement); el.dataset.gone = ''; el.inert = true; if (had) beside?.back.focus({ preventScroll: true }); setTimeout(() => el.remove(), FADES);
  };
  const tick = () => {
    const now = performance.now(), by = Math.min(now - last, 2.5 * BEAT); last = now; home();
    for (const each of [...up]) {
      if (each.stays || each.works || each.isTouched || document.hidden || each.el.contains(document.activeElement) || each.acts.length && each.el.closest('[data-offline]')) continue;
      each.left -= by; each.life.style.scale = `${Math.max(0, each.left / each.lasts)} 1`; if (each.left <= 0) go(each);
    }
    if (!up.length) { clearInterval(beat); beat = 0; }
  };
  const letGo = each => { each.works = false; each.left = each.lasts; PIU.working(each.b, false); };
  const press = async each => {
    const { server, acts, does, b } = each; if (each.works || !acts.length) return;
    each.works = true; PIU.working(b, true); try { await server.invokeMethodAsync(does, acts); go(each); } catch { letGo(each); }
  };
  PIU.afterADrop(() => up.filter(each => each.works).forEach(letGo));
  PIU.toast = (server, { id, words, picture, tone, label, does, href, act, group, counts, answers, lasts, dismiss, close }) => {
    if (id && heard.has(id)) return; heard.add(id);
    if (!host) { host = make('div', { className: 'piu-toasts', popover: 'manual', role: 'status', ariaLive: 'polite', ariaAtomic: 'false' }); addEventListener('keydown', e => { const on = e.key === 'Escape' && up.find(({ el }) => el.contains(document.activeElement)); if (!on) return; e.preventDefault(); e.stopImmediatePropagation(); go(on); }, true); }
    up.filter(({ acts }) => acts.some(each => answers?.includes(each))).forEach(go); beside = place();
    const same = group && up.find(each => each.group === group && !each.works); if (same) { same.acts.push(act); same.words.textContent = counts[same.acts.length - 2]; same.left = same.lasts; home(true); return; }
    const says = make('span', { textContent: words }), life = lasts ? make('span', { className: 'life' }) : '', name = label && make('span', { className: 'label', textContent: label });
    const b = !label ? make('span') : href ? make('a', { className: 'piu-btn act', href }, name) : make('button', { type: 'button', className: 'piu-btn act' }, name); if (label) Object.assign(b.dataset, { kind: 'quiet', tone: 'primary', size: 'small' });
    const x = make('button', { type: 'button', className: 'piu-iconbtn', ariaLabel: dismiss }, art(close)), el = make('div', { className: 'piu-toast' }, art(picture), says, b, x, life); Object.assign(x.dataset, { size: 'small', local: '' }); el.dataset.live = ''; if (tone) el.dataset.tone = tone;
    const each = { el, b, words: says, life, server, does, group, acts: act ? [act] : [], stays: !lasts, lasts, left: lasts };
    x.addEventListener('click', () => go(each)); if (href) b.addEventListener('click', () => go(each)); else if (label) b.addEventListener('click', () => press(each));
    el.addEventListener('pointerenter', () => { each.isTouched = true; }); el.addEventListener('pointerleave', () => { each.isTouched = false; }); el.addEventListener('transitionend', () => el.removeAttribute('data-live'));
    while (up.length >= MOST) go(up.find(({ stays }) => !stays) ?? up[0]);
    up.push(each); home(true); setTimeout(() => host.append(el), IS_HEARD_AFTER); if (!beat) { last = performance.now(); beat = setInterval(tick, BEAT); }
  };
  PIU.untoast = act => up.filter(({ acts, works }) => !works && acts.includes(act)).forEach(go);
})();
(() => {
  const TURNS = 5000, LINES = '.piu-patience [data-lines]'; let turn = 0;
  const next = () => {
    const all = document.querySelectorAll(LINES); if (!all.length) { clearInterval(turn); turn = 0; }
    all.forEach(({ firstChild: words, dataset }) => { const lines = dataset.lines.split('|'); words.data = lines[(lines.indexOf(words.data) + 1) % lines.length]; });
  };
  PIU.arrives(LINES, () => { turn ||= setInterval(next, TURNS); });
})();
