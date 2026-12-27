(() => {
  const shelf = name => `piu-kept-${name}`;
  const kept = name => { try { return localStorage.getItem(shelf(name)); } catch { return null; } };
  const keep = (name, value) => { try { if (value === null) localStorage.removeItem(shelf(name)); else localStorage.setItem(shelf(name), value); } catch { } };

  const less = matchMedia('(prefers-reduced-motion: reduce)'), calm = () => less.matches || document.documentElement.dataset.calm !== undefined;
  const closeUp = async el => {
    const held = el.contains(document.activeElement), beside = el.nextElementSibling ?? el.previousElementSibling, around = el.parentElement, { paddingTop } = getComputedStyle(el);
    if (!calm()) await Promise.allSettled([el.animate({ height: [`${el.offsetHeight}px`, '0px'], minHeight: ['0px', '0px'], paddingBlock: [paddingTop, '0px'], opacity: [1, 0], overflow: ['clip', 'clip'] }, { duration: 200, easing: 'ease-out' }).finished]);
    el.hidden = true; if (!held) return;
    const to = [...beside?.querySelectorAll('a[href], button') ?? []].find(each => each.getClientRects().length) ?? around; if (to === around) around.tabIndex = -1; to.focus({ preventScroll: true });
  };
  Object.assign(PIU, { kept, keep, calm, closeUp });
})();
(() => {
  const fades = CSS.supports('animation-timeline: scroll()'), px = n => `${Math.max(0, Math.min(28, n))}px`;
  const edge = rail => { if (fades) return; rail.style.setProperty('--fade-l', px(rail.scrollLeft)); rail.style.setProperty('--fade-r', px(rail.scrollWidth - rail.clientWidth - rail.scrollLeft)); };
  const PULLED = '.piu-rail, .piu-tabs, .piu-chips[data-rail]';
  document.addEventListener('scroll', e => { if (e.target.matches?.(PULLED)) edge(e.target); }, { capture: true, passive: true });
  PIU.arrives('.piu-rail', rail => {
    const on = rail.querySelector('[aria-current], [aria-pressed=true]');
    if (on) rail.scrollLeft += on.getBoundingClientRect().left - rail.getBoundingClientRect().left - (rail.clientWidth - on.offsetWidth) / 2;
  });
  PIU.arrives(PULLED, edge);
})();
(() => {
  const FOLD = ':is(details.piu-fold, details.piu-band, details.piu-filtermore)', KEPT = `${FOLD}[data-remember]`, OPEN = 'open', SHUT = 'shut';
  const keep = (fold, open) => PIU.keep(fold.dataset.remember, open ? OPEN : SHUT);
  PIU.arrives(KEPT, fold => { const was = PIU.kept(fold.dataset.remember); if (was) fold.open = was === OPEN; });
  document.addEventListener('click', e => {
    const fold = e.target.closest?.('summary')?.parentElement; if (!fold?.matches(KEPT) || e.defaultPrevented) return;
    keep(fold, !fold.open); if (fold.name && !fold.open) document.querySelectorAll(`${KEPT}[name="${CSS.escape(fold.name)}"]`).forEach(other => { if (other !== fold) keep(other, false); });
  });
  document.addEventListener('toggle', e => { if (e.target.matches?.(`${FOLD}[data-tells]`)) PIU.tell(e.target, e.target.dataset.tells, e.target.open); }, true);

  let shut = [];
  addEventListener('beforeprint', () => { shut = [...document.querySelectorAll(`${FOLD}:not([open])`)].map(fold => [fold, fold.name]); for (const [fold] of shut) { fold.name = ''; fold.open = true; } });
  addEventListener('afterprint', () => { for (const [fold, name] of shut) { fold.open = false; fold.name = name; } shut = []; });
})();
(() => {
  const TAKES = 420, counted = new WeakSet(), seen = el => { const at = el.getBoundingClientRect(); return at.bottom > 0 && at.top < innerHeight; };
  PIU.arrives('[data-count-from]', el => {
    if (counted.has(el)) return; counted.add(el); if (PIU.calm() || !seen(el)) return;
    const text = el.firstChild, last = text.data, to = +last.replace(/\D/g, ''), from = +el.dataset.countFrom, mark = /\D/.exec(last)?.[0] ?? '';
    const start = performance.now(), step = now => {
      const at = Math.min(1, Math.max(0, now - start) / TAKES), value = Math.round(from + (to - from) * (1 - (1 - at) ** 3));
      text.data = at < 1 ? String(value).replace(/\B(?=(?:\d{3})+$)/g, mark) : last; if (at < 1 && el.isConnected) requestAnimationFrame(step);
    };
    step(start);
  });
})();
