(() => {
  const page = document.querySelector('.sn-page'), TOP = '[data-sn-top]', FIRST = '[data-sn-first]', STRIP = '.piu-strip', PLAY = '[data-sn-play]', STOP = '[data-sn-stop]', PLAYS = '[data-sn-plays]', CARD = '.piu-sessioncard', TOWER = '.piu-skyline button.tower', ASKS = `${TOWER}, .sn-tile, .piu-built`, STORY = '[data-sn-story]';
  const FASTEST = 70, SLOWEST = 260, ALL_OF_IT = 4200, A_LOOK_AT_THE_LAST = 1200;
  const topOf = part => part.closest(TOP), skyOf = strip => document.getElementById(strip.dataset.moves), shownIn = strip => +strip.dataset.holds, listOf = (part, name) => JSON.parse(part.dataset[name]);

  const follow = (strip, at) => {
    const top = topOf(strip), isPulled = at !== shownIn(strip); PIU.lights.write(top.querySelector('[data-sn-total]'), listOf(top, 'snTotals')[at]);
    if (top.hasAttribute('data-sn-pulled') !== isPulled) top.toggleAttribute('data-sn-pulled', isPulled);
  };
  const settle = strip => {
    const at = shownIn(strip); if (strip.dataset.hears === undefined) { PIU.lights.go(strip, at); return; }
    PIU.lights.pick(strip, at); PIU.skyline.go(skyOf(strip), at); follow(strip, at);
  };

  let playing = null;
  const show = (top, isPlaying) => {
    const [play, end] = [PLAY, STOP].map(what => top.querySelector(what)), isThere = [play, end].includes(document.activeElement);
    play.hidden = isPlaying; end.hidden = !isPlaying; if (isThere) (isPlaying ? end : play).focus({ preventScroll: true });
  };
  const stop = () => { if (!playing) return; clearTimeout(playing.timer); const { strip } = playing; playing = null; show(topOf(strip), false); };
  const play = strip => {
    const last = shownIn(strip), sky = skyOf(strip), words = listOf(strip, 'words'), pause = Math.max(FASTEST, Math.min(SLOWEST, ALL_OF_IT / (last + 1)));
    const step = at => {
      if (at > last) { stop(); settle(strip); return; }
      PIU.lights.set(strip, at); PIU.skyline.go(sky, at, { isHeld: true }); follow(strip, at); PIU.lights.write(strip.querySelector('.say'), words[at]);
      playing.timer = setTimeout(() => step(at + 1), at === last ? A_LOOK_AT_THE_LAST : pause);
    };
    playing = { strip, timer: 0 }; show(topOf(strip), true); step(0);
  };

  const motion = () => PIU.calm() ? 'instant' : 'smooth', addressOf = id => `${location.pathname}?session=${id}`, seenIn = part => [...part.querySelectorAll('.piu-chartrow, .piu-built')].filter(one => one.checkVisibility());
  let already = null;
  const goOnReading = () => { const next = already && seenIn(already.part)[already.many]; if (next) { already = null; (next.matches('.piu-built') ? next : next.querySelector('.name')).focus({ preventScroll: true }); } };
  page.addEventListener('click', ({ target }) => {
    const card = target.closest(CARD); if (card) { if (card.closest(FIRST)) location.assign(addressOf(card.dataset.session)); else scrollTo({ top: 0, behavior: motion() }); }
    const jump = target.closest('[data-sn-jump]'); if (jump) { const to = jump.dataset.snJump, place = page.querySelector(to ? `[data-sn-card=${to}]` : PLAYS); place.focus({ preventScroll: true }); place.scrollIntoView({ block: to ? 'center' : 'start', behavior: motion() }); }
    const part = target.closest('[data-sn-more]')?.closest('.sn-part'); if (part) already = { part, many: seenIn(part).length };
  });

  page.addEventListener('sessionshown', ({ target, detail }) => { if (playing?.strip === target) stop(); follow(target, detail.at); });
  page.addEventListener('lightpicked', ({ target, detail }) => {
    if (!target.matches(`${FIRST} ${STRIP}`)) return; const at = +detail.to, id = listOf(topOf(target), 'snSessions')[at];
    if (id && at !== shownIn(target)) location.assign(addressOf(id)); else queueMicrotask(() => settle(target));
  });
  page.addEventListener('click', ({ target }) => {
    const by = target.closest(`${PLAY}, ${STOP}`); if (!by) return; const strip = topOf(by).querySelector(STRIP);
    if (by.matches(PLAY)) play(strip); else { stop(); settle(strip); }
  });

  let asked = null, readTo = 0, isFollowed = false; const bodyOf = story => story.querySelector('.body');
  page.addEventListener('click', ({ target }) => {
    const by = target.closest(ASKS), story = target.closest(STORY); if (story) { readTo = bodyOf(story).scrollTop; isFollowed = !!target.closest('[data-session]'); }
    if (!by || by.closest(FIRST)) return; if (playing && by.matches(TOWER)) { const { strip } = playing; stop(); settle(strip); }
    asked = by; readTo = 0; by.focus({ preventScroll: true });
  });
  page.addEventListener('openchanged', ({ target, detail }) => {
    if (!target.matches(STORY)) return; if (detail.open) { bodyOf(target).scrollTop = readTo; return; }
    if (document.activeElement === document.body || target.contains(document.activeElement)) asked?.focus({ preventScroll: true });
    if (isFollowed) { isFollowed = false; scrollTo({ top: 0, behavior: motion() }); }
  });
  addEventListener('popstate', () => {
    const strip = page.querySelector(`[data-sn-live] ${STRIP}`); if (!strip) return; const ids = listOf(topOf(strip), 'snSessions'), id = new URLSearchParams(location.search).get('session'), at = id ? ids.indexOf(id) : ids.length - 1;
    if (at >= 0 && at !== shownIn(strip)) PIU.lights.pick(strip, at);
  });

  new MutationObserver(seen => {
    goOnReading();
    const first = page.querySelector(FIRST); if (first && page.querySelector('[data-sn-live]')) { stop(); const down = scrollY; first.remove(); queueMicrotask(() => { if (scrollY !== down) scrollTo({ top: down, behavior: 'instant' }); }); }
    for (const { type, target } of seen) if (type === 'attributes' && target.matches(STRIP)) { stop(); follow(target, +target.querySelector('input').value); }
  }).observe(page, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-holds'] });
})();
