import { either, filled, inTheirWords, inWords, make, PASSES, PLAYED, PUMBILITY } from './community-words.js';

const DAY = 24 * 60 * 60, WEEK = 7 * DAY, LAST_DAY = 27, LIT = 1500, TOO_CLOSE = 6;
const PICTURES = { [PUMBILITY]: 'Popularity', [PASSES]: 'Done' };

export function start(home, server) {
  const $ = what => home.querySelector(what), all = what => home.querySelectorAll(what), words = JSON.parse(home.dataset.cmWords);
  const { back, count, faceFrom, passed, phrase } = inTheirWords(words);
  let numbers, places, ahead, sessions = [], stat = PLAYED, at = 0;

  const read = () => {
    const { now, today, people, sessions, wins, charts, ...rest } = JSON.parse(home.dataset.cmNumbers);
    numbers = {
      ...rest,
      people: people.map(([name, picture, id, isYou]) => ({ name, picture, to: `/Player/${id}`, isYou })),
      sessions: sessions.map(([who, at, upscores, sums, wins]) => ({ who, at, isLate: at > now - WEEK, ago: today - Math.floor(at / DAY), isFirst: upscores === null, upscores, sums, wins })),
      wins: wins.map(([picture, says, chart, score, band, pool, tells]) => ({ picture, says, chart: charts[chart], score, band, pool, tells }))
    };
    ahead = Date.now() / 1000 - now;
  };
  const readPlaces = () => { places = JSON.parse(home.dataset.cmPlaces); };

  const sumOf = (session, which = stat) => session.sums[numbers.stats.indexOf(which)];
  const earnedIn = (session, which = stat) => which === PUMBILITY ? { sum: 2, gained: sumOf(session, which) } : { sum: sumOf(session, which) };
  const winsOf = session => session.wins.map(win => numbers.wins[win]).filter(({ tells }) => tells.includes(stat));
  const didIn = ({ isFirst, upscores, sums }) => passed(isFirst, sums[numbers.stats.indexOf(PASSES)], upscores);

  const copyOf = name => {
    const copy = $(`[data-cm-pool] [data-cm-pattern="${CSS.escape(name)}"]`).cloneNode(true);
    copy.removeAttribute('data-cm-pattern');
    return copy;
  };
  const line = ({ picture, says, chart, pool }) => {
    if (chart) return [...copyOf(chart[3]).childNodes, make('span', make('b', says), ` · ${chart[1]}`)];
    return [copyOf(picture), make('span', ...pool === null ? [make('b', says)] : filled(words.reached, make('b', says)))];
  };
  const named = ([id, name, jacket, sign]) => {
    const link = copyOf('chart'), picture = link.querySelector('img.piu-jacket');
    link.href = `/Chart/${id}`;
    link.querySelectorAll(':scope > .piu-bubble').forEach(bubble => bubble.remove());
    link.prepend(...copyOf(sign).childNodes);
    picture.src = jacket;
    picture.nextElementSibling.dataset.first = name.charAt(0);
    link.querySelector('.name').textContent = name;
    return link;
  };
  const scored = (score, band) => {
    const copy = copyOf(`score-${band}`);
    copy.querySelector('.n').textContent = score;
    return copy;
  };
  const why = (...inside) => Object.assign(make('span', ...inside), { className: 'why' });
  const row = ({ picture, says, chart, score, band, pool }) => {
    if (chart) return make('li', named(chart), why(copyOf(picture), says), ...score ? [scored(score, band)] : []);
    return Object.assign(make('li', copyOf(picture), make('b', says), ...pool ? [why(pool)] : []), { className: 'said' });
  };
  const best = session => {
    if (PICTURES[stat]) return [copyOf(PICTURES[stat]), make('span', make('b', phrase(stat, earnedIn(session))))];
    const wins = winsOf(session), win = wins.find(({ chart }) => chart && stat === PLAYED) ?? wins[0];
    if (win) return line(win);
    if (stat === PLAYED && didIn(session)) return [copyOf('Done'), make('span', didIn(session))];
    const earned = stat === PLAYED ? numbers.stats.find(which => which !== PLAYED && sumOf(session, which)) : stat;
    return earned ? [copyOf(PICTURES[earned] ?? 'Titles'), make('span', make('b', phrase(earned, earnedIn(session, earned))))] : [];
  };

  function aim() {
    const field = $('[data-cm-field]');
    if (!field) return;
    const lights = numbers.people.map(() => 0), days = numbers.people.map(() => new Set());
    for (const session of numbers.sessions.filter(session => sumOf(session))) {
      lights[session.who] = Math.max(lights[session.who], session.ago === 0 ? 2 : session.isLate ? 1 : 0);
      days[session.who].add(session.ago);
    }
    field.dataset.lights = lights.join('');
    field.toggleAttribute('data-earned', stat !== PLAYED);
    field.querySelectorAll('li > button').forEach(face => {
      face.dataset.v = lights[face.dataset.at];
      face.querySelectorAll('.days > i').forEach((day, i) => {
        const ago = LAST_DAY - i;
        if (days[face.dataset.at].has(ago)) day.dataset.v = ago === 0 ? 2 : 1; else delete day.dataset.v;
      });
    });
  }

  function tell(to) {
    const card = $('[data-cm-session]'), field = $('[data-cm-field]'), part = what => card.querySelector(`[data-cm-${what}]`);
    if (!card) return;
    at = Math.max(0, Math.min(sessions.length - 1, to));
    const session = sessions[at];
    card.hidden = !session;
    if (field) PIU.lights.go(field, session ? session.who : null);
    if (!session) return;
    const who = numbers.people[session.who], [place, up] = places[session.who] ?? [], name = part('name'), way = part('row');
    part('face').replaceChildren(faceFrom(copyOf('face'), who));
    name.href = who.to;
    name.querySelector('.name').textContent = who.name;
    name.querySelector('.piu-sign').hidden = !who.isYou;
    way.hidden = !place;
    if (place) {
      way.textContent = `#${count(place)}`;
      way.setAttribute('aria-label', inWords(words.showTheRow, way.textContent));
    }
    part('ago').textContent = back(Math.max(0, Date.now() / 1000 - ahead - session.at));
    part('did').replaceChildren(...best(session));
    part('gains').textContent = [didIn(session), sumOf(session, PUMBILITY) && phrase(PUMBILITY, earnedIn(session, PUMBILITY)), up > 0 && inWords(either(words.upInAWeek, up), count(up))].filter(Boolean).join(' · ');
    part('wins').replaceChildren(...winsOf(session).map(row));
    for (const step of card.querySelectorAll('[data-cm-step]')) step.disabled = !sessions[at + +step.dataset.cmStep];
  }

  function light(which) {
    stat = which;
    sessions = numbers.sessions.filter(session => sumOf(session));
    home.toggleAttribute('data-cm-earned', stat !== PLAYED);
    aim();
  }

  const rowAt = place => [...all('[data-cm-board="Combined"] .piu-board > .row:not(.pinned)')].find(row => row.querySelector('.place').textContent === count(place));
  const reached = row => {
    row.style.position = 'static';
    row.scrollIntoView({ block: 'center', behavior: PIU.calm() ? 'instant' : 'smooth' });
    row.style.position = '';
    row.dataset.lit = '';
    setTimeout(() => row.removeAttribute('data-lit'), LIT);
    row.querySelector('.open').focus({ preventScroll: true });
  };
  const showRow = async who => {
    const place = places[who]?.[0];
    if (!place) return;
    if (!rowAt(place)) await server.invokeMethodAsync('Show', place);
    PIU.goTo(() => rowAt(place), reached);
  };
  const pick = who => {
    const its = session => session.who === who;
    if (!sessions.some(its) && numbers.sessions.some(its)) {
      PIU.lights.go($('[data-cm-stats]'), PLAYED);
      light(PLAYED);
    }
    if (sessions.some(its)) tell(sessions.findIndex(its));
    else {
      tell(at);
      void showRow(who);
    }
  };

  home.addEventListener('lightpicked', ({ target, detail }) => {
    if (target.matches('[data-cm-field]')) pick(+detail.to);
    if (!target.matches('[data-cm-stats]')) return;
    light(detail.to);
    tell(0);
    const added = target.querySelector('[aria-pressed=true]').textContent.trim();
    $('[data-cm-aloud]').textContent = sessions.length ? inWords(words.theLastBy, added, numbers.people[sessions[0].who].name) : added;
  });
  let isAway = false;
  const askToOpen = open => void server.invokeMethodAsync('Open', open.closest('.row').querySelector('[data-cm-open]').dataset.cmOpen);
  home.addEventListener('click', e => {
    const by = e.target.closest('button, a');
    if (by?.matches('[data-cm-step]')) tell(at + +by.dataset.cmStep);
    else if (by?.matches('[data-cm-row]')) void showRow(sessions[at].who);
    else if (by?.matches('.piu-board .open') && by.getAttribute('aria-expanded') !== 'true') askToOpen(by);
    else if (by?.matches('.piu-pager > a[href], .piu-board a.go') && PIU.isPlain(e) && !isAway) {
      e.preventDefault();
      server.invokeMethodAsync('Turn', +new URL(by.href).searchParams.get('Page')).catch(() => location.assign(by.href));
    }
  });
  document.addEventListener('components-reconnect-state-changed', ({ detail }) => {
    isAway = detail.state !== 'hide';
    if (!isAway) all('.piu-board .open[aria-expanded="true"]').forEach(askToOpen);
  }, true);

  const head = $('[data-cm-head]'), clock = $('[data-cm-clock]');
  if (clock) clock.textContent = inWords(words.clock, new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', timeZone: clock.dataset.cmZone }).format(), clock.dataset.cmCity);
  const makeRoom = () => {
    const buttons = head.querySelector('.piu-actions'), name = document.createRange();
    head.removeAttribute('data-cm-long');
    if (!buttons) return;
    name.selectNodeContents(head.querySelector('h1'));
    const [its, theirs] = [name.getBoundingClientRect(), buttons.getBoundingClientRect()];
    head.toggleAttribute('data-cm-long', its.right > theirs.left - TOO_CLOSE && its.top < theirs.bottom && theirs.top < its.bottom);
  };
  new ResizeObserver(makeRoom).observe(head);
  void document.fonts.ready.then(makeRoom);

  new MutationObserver(all => {
    const { turn } = numbers;
    readPlaces();
    if (all.some(({ attributeName }) => attributeName === 'data-cm-numbers')) {
      const who = sessions[at]?.who;
      read();
      const isNew = numbers.turn !== turn, shows = isNew ? numbers.people.findIndex(({ isYou }) => isYou) : who;
      if (isNew && $('[data-cm-stats]')) PIU.lights.go($('[data-cm-stats]'), PLAYED);
      light(isNew ? PLAYED : stat);
      at = sessions.findIndex(session => session.who === shows);
      makeRoom();
    }
    tell(at);
  }).observe(home, { attributes: true, attributeFilter: ['data-cm-numbers', 'data-cm-places'] });

  read();
  readPlaces();
  light(PLAYED);
  tell(0);
}
