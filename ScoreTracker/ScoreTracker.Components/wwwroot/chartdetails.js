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
  Object.assign(PIU, { playFrom });
})();
