(() => {
  const VIDEO = '.piu-video', ASKS_EVERY = 250;
  let film = null;
  const reelOf = video => video.querySelector('.reel'), tell = at => film.reel.dispatchEvent(new CustomEvent('filmat', { bubbles: true, detail: at }));
  const post = words => film.frame.contentWindow.postMessage(JSON.stringify(words), film.home), command = (func, ...args) => post({ event: 'command', func, args });
  const say = (reel, isOffline) => { reel.closest(VIDEO).querySelector(':scope > .line').hidden = !isOffline; };
  const stop = () => {
    if (!film) return; clearInterval(film.asks); tell(null); const { reel, box } = film; film = null;
    box.remove(); reel.dataset.state = 'ready'; reel.querySelector('.start').removeAttribute('aria-busy');
  };
  const play = (reel, from) => {
    stop(); say(reel, !navigator.onLine); if (!navigator.onLine) return;
    const start = reel.querySelector('.start'), box = document.createElement('div'), frame = document.createElement('iframe'), address = new URL(reel.dataset.film), mine = film = { reel, box, frame, home: address.origin, asks: 0, answers: false, next: null };
    address.searchParams.set('start', String(Math.floor(from)));
    Object.assign(frame, { title: reel.dataset.song, allow: 'autoplay; encrypted-media', allowFullscreen: true, referrerPolicy: 'strict-origin-when-cross-origin', src: address.href });
    frame.addEventListener('load', () => {
      if (film !== mine) return; const had = document.activeElement === start; reel.dataset.state = 'playing'; if (had) box.focus({ preventScroll: true });
      film.asks = setInterval(() => { if (reel.isConnected) post({ event: 'listening', id: 1, channel: 'widget' }); else stop(); }, ASKS_EVERY);
    }, { once: true });
    Object.assign(box, { className: 'player', tabIndex: -1 }); box.append(frame); reel.dataset.state = 'loading'; start.setAttribute('aria-busy', 'true'); reel.append(box);
  };
  const goTo = at => { command('seekTo', at, true); command('playVideo'); tell(at); };
  const playFrom = (video, at) => {
    const reel = video && reelOf(video); if (!reel) return;
    if (film?.reel !== reel) play(reel, at); else if (film.answers) goTo(at); else film.next = at;
  };
  addEventListener('message', e => {
    if (!film || e.source !== film.frame.contentWindow || e.origin !== film.home) return;
    let at; try { at = JSON.parse(e.data).info?.currentTime; } catch { return; }
    if (!film.answers) { film.answers = true; clearInterval(film.asks); if (film.next !== null) { goTo(film.next); return; } }
    if (typeof at === 'number') tell(at);
  });
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-watch], [data-unwatch]'), video = by?.closest(VIDEO); if (!video) return; const reel = reelOf(video);
    if (by.matches('[data-unwatch]')) { stop(); reel.querySelector('.start').focus({ preventScroll: true }); } else if (film?.reel !== reel) play(reel, +reel.dataset.from);
  });
  document.addEventListener('close', e => { if (film && e.target.contains(film.reel)) stop(); }, true);
  addEventListener('online', () => document.querySelectorAll(`${VIDEO} > .line`).forEach(line => { line.hidden = true; }));
  PIU.arrives(`${VIDEO} .reel[data-plays]`, reel => play(reel, +reel.dataset.from));
  Object.assign(PIU, { playFrom, isPlaying: video => !!film && !!video && video.contains(film.reel) });
})();
(() => {
  const LINE = '.piu-song > .bars[data-video]', STEP = 5, LEAP = 20, spots = new WeakMap(), hold = (at, from, to) => Math.max(from, Math.min(to, at)), clock = at => `${Math.floor(at / 60)}:${String(Math.floor(at % 60)).padStart(2, '0')}`;
  const longOf = line => +line.dataset.long;
  const show = (line, at) => { const now = line.querySelector(':scope > .now'); now.hidden = at === null; if (at !== null) now.style.left = `${100 * at / longOf(line)}%`; };
  const say = (line, at) => { line.setAttribute('aria-valuenow', Math.floor(at)); line.setAttribute('aria-valuetext', clock(at)); };
  const pick = (by, at) => by.dispatchEvent(new CustomEvent('songpicked', { bubbles: true, detail: at }));
  const play = (line, at) => { say(line, at); pick(line, at); PIU.playFrom(document.getElementById(line.dataset.video), +line.dataset.starts + at); };
  const put = (line, at) => { spots.set(line, at); show(line, at); };
  document.addEventListener('filmat', e => {
    const video = e.target.closest('.piu-video'); if (!video?.id) return;
    for (const line of document.querySelectorAll(`${LINE}[data-video="${CSS.escape(video.id)}"]`)) {
      if (e.detail === null) { show(line, null); continue; }
      const at = hold(e.detail - line.dataset.starts, 0, longOf(line)); put(line, at); if (document.activeElement !== line) say(line, at);
    }
  });
  document.addEventListener('click', e => {
    const by = e.target.closest?.('[data-plays-from]'); if (by) { PIU.playFrom(document.getElementById(by.dataset.video), +by.dataset.playsFrom); if (by.dataset.at) pick(by, +by.dataset.at); return; }
    const line = e.target.closest?.(LINE); if (!line) return;
    const { left, width } = line.getBoundingClientRect(); play(line, hold((e.clientX - left) / width, 0, 1) * longOf(line));
  });
  document.addEventListener('keydown', e => {
    const line = e.target.closest?.(LINE); if (!line || e.altKey || e.ctrlKey || e.metaKey) return; const at = spots.get(line) ?? 0;
    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); play(line, at); return; }
    const to = { ArrowRight: at + STEP, ArrowUp: at + STEP, ArrowLeft: at - STEP, ArrowDown: at - STEP, PageUp: at + LEAP, PageDown: at - LEAP, Home: 0, End: longOf(line) - STEP }[e.key]; if (to === undefined) return;
    e.preventDefault(); const next = hold(to, 0, longOf(line) - 1); put(line, next); if (PIU.isPlaying(document.getElementById(line.dataset.video))) play(line, next); else say(line, next);
  });
  document.addEventListener('focusout', e => { if (e.target.matches?.(LINE) && !PIU.isPlaying(document.getElementById(e.target.dataset.video))) show(e.target, null); });
})();
(() => {
  const BUSY = 'input:not([type=radio], [type=checkbox], [type=button]), textarea, select, [contenteditable], [role^=menu], [role=listbox]';
  document.addEventListener('keydown', e => {
    const key = e.key?.toUpperCase(); if (key !== 'J' && key !== 'K' || e.defaultPrevented || e.repeat || e.ctrlKey || e.metaKey || e.altKey || e.isComposing || e.target.closest?.(BUSY) || document.querySelector('.piu-float:popover-open')) return;
    const within = [...document.querySelectorAll('dialog:modal')].at(-1) ?? document, by = [...within.querySelectorAll(`.piu-walk[data-key="${key}"]:enabled`)].find(each => each.checkVisibility());
    if (by) { e.preventDefault(); by.click(); }
  });
})();
