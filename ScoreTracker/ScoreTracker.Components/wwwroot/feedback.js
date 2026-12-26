(() => {
  const root = document.documentElement, CARD = '#components-reconnect-modal.piu-reconnect', ACTS = ':is(button, select, input:is([type=checkbox], [type=radio], [type=range])):is([class*="piu-"], [class*="piu-"] *)';
  const HERE = '[command], [popovertarget], [data-copy], [data-share], [data-local], [data-local] *, [role=tab], [aria-busy=true], :disabled', LEAVES = 'a[href]:not([href^="#"], [target=_blank])', TYPED = 'textarea, input:is(:not([type]), [type=text], [type=url], [type=number])';
  const A_MOMENT = 500, card = () => document.querySelector(CARD), all = (what, within = document) => [...within.querySelectorAll(what)];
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
  document.addEventListener('input', e => { if (!e.isTrusted) return; if (e.target.matches?.(TYPED)) wrote.add(e.target); if (e.target.closest?.('[data-offline]')) missed.add(e.target); }, true);

  const SAYS_NOTHING = 2000, SAYS_IT_IS_BACK = 2000, topmost = () => all('dialog:modal').at(-1) ?? document.body;
  let up = false, isAway = false, late = 0, gone = 0, from = null;
  const show = c => {
    const to = topmost(), isUp = c.matches(':popover-open'); if (isUp && c.parentElement === to) return;
    const on = c.contains(document.activeElement) ? document.activeElement : null; if (isUp) c.hidePopover(); to.append(c); c.showPopover(); on?.focus({ preventScroll: true });
  };
  const hide = c => { const had = c.contains(document.activeElement); up = false; if (c.matches(':popover-open')) c.hidePopover(); if (had) from?.focus({ preventScroll: true }); };
  const call = () => { const c = card(); if (!c?.dataset.state) return; c.removeAttribute('data-called'); void c.offsetWidth; c.dataset.called = ''; isAway = false; up = true; show(c); };
  const line = state => {
    const c = card(), wasSilent = c.dataset.late !== undefined && c.dataset.called === undefined, had = c.contains(document.activeElement), isBack = state === 'back';
    root.toggleAttribute('data-offline', !isBack); clearTimeout(gone); if (state !== 'trying') { clearTimeout(late); isAway = false; }
    if (isBack && wasSilent) { c.removeAttribute('data-late'); hide(c); return; }
    if (state === 'lost') { c.removeAttribute('data-called'); c.dataset.late = ''; late = setTimeout(() => c.removeAttribute('data-late'), SAYS_NOTHING); } else if (state !== 'trying') c.removeAttribute('data-late');
    if (isBack) gone = setTimeout(() => hide(c), SAYS_IT_IS_BACK);
    const words = [...wrote].filter(field => field.isConnected && field.value.trim()).map(field => field.value).join('\n'); c.toggleAttribute('data-typed', words !== ''); all('[data-line=copy]', c).forEach(b => { b.dataset.copy = words; });
    c.dataset.state = state === 'lost' ? 'trying' : state; if (!isAway) { up = true; show(c); }
    if (had && !document.activeElement?.checkVisibility()) (all('button', c).find(b => b.checkVisibility()) ?? c).focus({ preventScroll: true });
  };

  const STATES = { show: 'lost', retrying: 'trying', hide: 'back', failed: 'failed', paused: 'paused', rejected: 'ended', 'resume-failed': 'ended' };
  document.addEventListener('components-reconnect-state-changed', e => { if (e.target === card()) line(STATES[e.detail.state]); }, true);
  const again = async () => { line('trying'); try { const isBack = await Blazor.reconnect() || await Blazor.resumeCircuit(); if (root.dataset.offline !== undefined) line(isBack ? 'back' : 'ended'); } catch { line('failed'); } };
  const ANSWERS = { again, resume: () => Blazor.resumeCircuit(), reload: () => location.reload() };
  document.addEventListener('click', e => {
    const c = card(), b = e.target.closest?.('button'); if (!b || !c?.contains(b)) return;
    if (b.matches('.hide')) { isAway = true; hide(c); } else void ANSWERS[b.dataset.line]?.();
  });
  document.addEventListener('focusin', e => { const c = card(); if (c?.contains(e.target) && e.relatedTarget && !c.contains(e.relatedTarget)) from = e.relatedTarget; });
  for (const type of ['toggle', 'close']) document.addEventListener(type, () => { if (up && card()) show(card()); }, true);
  for (const type of ['online', 'visibilitychange']) addEventListener(type, () => { if (!document.hidden && card()?.dataset.state === 'failed') void again(); });
  PIU.arrives('#blazor-error-ui[data-tells]', bar => new MutationObserver(() => { if (bar.style.display === 'block') line('crashed'); }).observe(bar, { attributes: true, attributeFilter: ['style'] }));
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
  const MOST = 3, BEAT = 100, FADES = 240, IS_HEARD_AFTER = 100, up = []; let host = null, beat = 0, last = 0;
  const make = (tag, given, ...inside) => { const el = Object.assign(document.createElement(tag), given); el.append(...inside); return el; };
  const art = svg => { const box = document.createElement('template'); box.innerHTML = svg; return box.content; };
  const home = after => {
    const to = [...document.querySelectorAll('dialog:modal')].at(-1) ?? document.body; if (host.parentElement === to && host.matches(':popover-open') && !after) return;
    const on = host.contains(document.activeElement) ? document.activeElement : null; if (host.matches(':popover-open')) host.hidePopover();
    to.append(host); host.showPopover(after ? { source: after } : undefined); on?.focus({ preventScroll: true });
  };
  const go = each => {
    const at = up.indexOf(each), { el, from, acts, server } = each; if (at < 0) return; up.splice(at, 1); if (acts.length) server.invokeMethodAsync('Forget', acts).catch(() => { });
    const had = el.contains(document.activeElement); el.dataset.gone = ''; el.inert = true; if (had && from?.isConnected) from.focus({ preventScroll: true }); setTimeout(() => el.remove(), FADES);
  };
  const tick = () => {
    const now = performance.now(), by = Math.min(now - last, 2.5 * BEAT); last = now; home();
    for (const each of [...up]) {
      if (each.stays || each.works || each.isTouched || document.hidden || each.el.contains(document.activeElement) || each.acts.length && each.el.closest('[data-offline]')) continue;
      each.left -= by; each.life.style.scale = `${Math.max(0, each.left / each.lasts)} 1`; if (each.left <= 0) go(each);
    }
    if (!up.length) { clearInterval(beat); beat = 0; }
  };
  const press = async (each, b) => {
    const { server, acts, does } = each; if (each.works || !acts.length) return;
    if (does === 'TryAgain') { server.invokeMethodAsync(does, acts).catch(() => { }); go(each); return; }
    each.works = true; PIU.working(b, true); try { await server.invokeMethodAsync(does, acts); go(each); } catch { each.works = false; PIU.working(b, false); }
  };
  PIU.toast = (server, { words, picture, tone, label, does, href, act, group, counts, lasts, dismiss, close }) => {
    const same = group && up.find(each => each.group === group && !each.works); if (same) { same.acts.push(act); same.words.textContent = counts[same.acts.length - 2]; same.left = same.lasts; return; }
    const from = document.activeElement, says = make('span', { textContent: words }), life = lasts ? make('span', { className: 'life' }) : '', name = label && make('span', { className: 'label', textContent: label });
    const b = !label ? make('span') : href ? make('a', { className: 'piu-btn act', href }, name) : make('button', { type: 'button', className: 'piu-btn act' }, name); if (label) Object.assign(b.dataset, { kind: 'quiet', tone: 'primary', size: 'small' });
    const x = make('button', { type: 'button', className: 'piu-iconbtn', ariaLabel: dismiss }, art(close)), el = make('div', { className: 'piu-toast' }, art(picture), says, b, x, life); Object.assign(x.dataset, { size: 'small', local: '' }); el.dataset.live = ''; if (tone) el.dataset.tone = tone;
    const each = { el, words: says, life, server, does, group, acts: act ? [act] : [], stays: !lasts, lasts, left: lasts, from };
    x.addEventListener('click', () => go(each)); if (href) b.addEventListener('click', () => go(each)); else if (label) b.addEventListener('click', () => press(each, b));
    el.addEventListener('pointerenter', () => { each.isTouched = true; }); el.addEventListener('pointerleave', () => { each.isTouched = false; }); el.addEventListener('transitionend', () => el.removeAttribute('data-live'));
    if (!host) { host = make('div', { className: 'piu-toasts', popover: 'manual', role: 'status', ariaLive: 'polite', ariaAtomic: 'false' }); addEventListener('keydown', e => { const on = e.key === 'Escape' && up.find(({ el }) => el.contains(document.activeElement)); if (!on) return; e.preventDefault(); e.stopImmediatePropagation(); go(on); }, true); }
    while (up.length >= MOST) go(up.find(({ stays }) => !stays) ?? up[0]);
    up.push(each); home(from === document.body ? undefined : from); setTimeout(() => host.append(el), IS_HEARD_AFTER); if (!beat) { last = performance.now(); beat = setInterval(tick, BEAT); }
  };
})();
(() => {
  const TURNS = 5000, LINES = '.piu-patience [data-lines]'; let turn = 0;
  const next = () => {
    const all = document.querySelectorAll(LINES); if (!all.length) { clearInterval(turn); turn = 0; }
    all.forEach(({ firstChild: words, dataset }) => { const lines = dataset.lines.split('|'); words.data = lines[(lines.indexOf(words.data) + 1) % lines.length]; });
  };
  PIU.arrives(LINES, () => { turn ||= setInterval(next, TURNS); });
})();
