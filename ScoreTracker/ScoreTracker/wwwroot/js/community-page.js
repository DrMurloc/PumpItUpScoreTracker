import { atTheStart, either, filled, inTheirWords, inWords, make, PASSES, PLAYED, PUMBILITY } from './community-words.js';

const DAY = 24 * 60 * 60, WEEK = 7 * DAY, LAST_DAY = 27, LIT = 1500, TOO_CLOSE = 6, SESSIONS_AT_ONCE = 12, MEMBERS_AT_ONCE = 40, A_PAUSE = 150, WIDE = 960;
const RANKING = 'ranking', MEMBERS = 'members';
const PICTURES = { [PUMBILITY]: 'Popularity', [PASSES]: 'Done' };

const smoothly = () => PIU.calm() ? 'instant' : 'smooth';
const tabsOf = home => {
  const links = [...home.querySelectorAll('.piu-tabs > a')];
  return new Map([...home.querySelectorAll('[data-cm-part]')].map((part, i) => [part.dataset.cmPart, links[i]]));
};
const offerMore = (button, left, atOnce, words) => {
  const label = button.querySelector('.label'), says = inWords(words, Math.min(left, atOnce));
  button.hidden = left <= 0;
  if (label.textContent !== says) label.textContent = says;
};

const goOnFrom = (row, press) => { if (press.detail === 0) row?.querySelector('a')?.focus({ preventScroll: true }); };

export function show(home, tab) {
  const tabs = tabsOf(home), body = home.querySelector('.cm-body');
  if (body.dataset.on === tab) return;
  body.dataset.on = tab;
  tabs.forEach((link, its) => { if (its === tab) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current'); });
  history.replaceState(history.state, '', tabs.get(tab).href);
}

const plain = words => words.normalize('NFKD').replace(/\p{M}/gu, '').toLowerCase().trim();
PIU.arrives('[data-cm-roster]', roster => {
  const part = roster.closest('[data-cm-part]'), box = part.querySelector('[data-cm-find] input'), more = part.querySelector('[data-cm-more]'), words = JSON.parse(roster.closest('[data-cm-one]').dataset.cmWords);
  let most = MEMBERS_AT_ONCE, soon = 0;
  const found = () => {
    const its = plain(box.value);
    return [...roster.querySelectorAll(':scope > [data-cm-member]')].filter(row => plain(row.querySelector('.piu-player > .name').textContent).includes(its));
  };
  const comeNear = () => roster.dispatchEvent(new CustomEvent('memberscame', { bubbles: true }));
  const look = () => {
    const fits = found(), shown = new Set(fits.slice(0, most));
    for (const row of roster.querySelectorAll(':scope > [data-cm-member]')) row.hidden = !shown.has(row);
    roster.querySelector('[data-cm-nobody]').hidden = fits.length > 0;
    offerMore(more, fits.length - most, MEMBERS_AT_ONCE, words.showMore);
    clearTimeout(soon);
    soon = setTimeout(comeNear, A_PAUSE);
  };
  box.addEventListener('input', () => { most = MEMBERS_AT_ONCE; look(); });
  more.addEventListener('click', e => {
    most += MEMBERS_AT_ONCE;
    look();
    goOnFrom(found()[most - MEMBERS_AT_ONCE], e);
  });
  new MutationObserver(look).observe(roster, { childList: true });
  look();
});
PIU.arrives('.cm-tooling > .piu-fold', fold => { if (innerWidth >= WIDE) fold.open = true; });

let hearOfTheLine = () => {};
document.addEventListener('components-reconnect-state-changed', ({ detail }) => hearOfTheLine(detail.state), true);

export function start(home, server) {
  const $ = what => home.querySelector(what), all = what => home.querySelectorAll(what), words = JSON.parse(home.dataset.cmWords);
  const { back, count, faceFrom, figure, formOf, passed, phrase, players, short } = inTheirWords(words);
  const daysOf = () => $('[data-cm-days]'), dayName = (ago, isLong) => PIU.lights.dayName(daysOf(), ago, isLong);
  let numbers, places, ahead, sessions = [], stat = PLAYED, day = null, at = 0, most = SESSIONS_AT_ONCE;

  const read = () => {
    const { now, today, countries, people, sessions, wins, charts, ...rest } = JSON.parse(home.dataset.cmNumbers);
    numbers = {
      ...rest,
      people: people.map(([name, picture, id, isYou, country]) => ({ name, picture, to: `/Player/${id}`, isYou, country: countries[country] })),
      sessions: sessions.map(([who, at, upscores, sums, wins]) => ({ who, at, isLate: at > now - WEEK, ago: today - Math.floor(at / DAY), isFirst: upscores === null, upscores, sums, wins })),
      wins: wins.map(([picture, says, chart, score, band, pool, tells]) => ({ picture, says, chart: charts[chart], score, band, pool, tells }))
    };
    ahead = Date.now() / 1000 - now;
  };
  const readPlaces = () => { places = JSON.parse(home.dataset.cmPlaces); };

  const sumOf = (session, which = stat) => session.sums[numbers.stats.indexOf(which)];
  const earnedIn = (session, which = stat) => which === PUMBILITY ? { sum: 2, gained: sumOf(session, which) } : { sum: sumOf(session, which) };
  const sumsOn = (which, ago) => {
    const [sum, gained] = [numbers.days[ago][numbers.stats.indexOf(which)]].flat();
    return { sum, gained };
  };
  const winsOf = session => session.wins.map(win => numbers.wins[win]).filter(({ tells }) => PICTURES[stat] || tells.includes(stat));
  const since = ({ at }) => Math.max(0, Date.now() / 1000 - ahead - at);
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
  const winRow = ({ picture, says, chart, score, band, pool }) => {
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

  const lightOf = ({ ago, isLate }) => ago === (day ?? 0) ? 2 : (day === null ? isLate : ago > day && ago < day + 7) ? 1 : 0;
  function aim() {
    const field = $('[data-cm-field]');
    if (!field) return;
    const lights = numbers.people.map(() => 0), days = numbers.people.map(() => new Set());
    for (const session of numbers.sessions.filter(session => sumOf(session))) {
      lights[session.who] = Math.max(lights[session.who], lightOf(session));
      days[session.who].add(session.ago);
    }
    field.dataset.lights = lights.join('');
    field.toggleAttribute('data-earned', stat !== PLAYED);
    field.querySelectorAll('li > button').forEach(face => {
      face.dataset.v = lights[face.dataset.at];
      face.querySelectorAll('.days > i').forEach((lamp, i) => {
        const ago = LAST_DAY - i;
        if (days[face.dataset.at].has(ago)) lamp.dataset.v = ago === 0 ? 2 : 1; else delete lamp.dataset.v;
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
    part('ago').textContent = day === null ? back(since(session)) : dayName(day);
    part('did').replaceChildren(...best(session));
    part('gains').textContent = [didIn(session), sumOf(session, PUMBILITY) && phrase(PUMBILITY, earnedIn(session, PUMBILITY)), up > 0 && inWords(either(words.upInAWeek, up), count(up))].filter(Boolean).join(' · ');
    part('wins').replaceChildren(...winsOf(session).map(winRow));
    for (const step of card.querySelectorAll('[data-cm-step]')) step.disabled = !sessions[at + +step.dataset.cmStep];
  }

  function offer() {
    const picks = $('[data-cm-stats]'), days = daysOf();
    if (!picks) return;
    const isOffered = which => which === PLAYED || which === stat || (day === null ? numbers.week[which]?.[0] : numbers.days.some((_, ago) => sumsOn(which, ago).sum));
    PIU.lights.stats(picks, Object.fromEntries(numbers.stats.filter(isOffered).map(which => {
      if (day === null) return [which, { figure: numbers.week[which][0], words: numbers.week[which][1] }];
      const sums = sumsOn(which, day);
      return [which, sums.sum ? { figure: figure(which, sums), words: inWords(formOf(which, sums), '').trim() } : { words: words.stats[which].bare }];
    })));
    $('[data-cm-covers]').textContent = day === null ? words.covers : atTheStart(dayName(day, true));
    if (days) PIU.lights.days(days, numbers.days.map((_, ago) => {
      const sums = sumsOn(stat, ago);
      return { count: sums.sum, words: stat === PLAYED ? players(sums.sum) : sums.sum ? phrase(stat, sums) : words.stats[stat].none };
    }).reverse(), stat !== PLAYED);
  }

  const late = session => {
    const row = copyOf('late'), who = numbers.people[session.who], part = what => row.querySelector(`[data-cm-${what}]`), name = part('name'), did = didIn(session), gained = sumOf(session, PUMBILITY), wins = winsOf(session);
    row.dataset.light = session.ago === 0 ? 2 : session.isLate ? 1 : 0;
    part('face').replaceWith(faceFrom(copyOf('face'), who));
    name.href = who.to;
    name.querySelector('.name').textContent = who.name;
    name.querySelector('.piu-sign').hidden = !who.isYou;
    if (who.country) name.querySelector('.flag').src = who.country[1];
    else {
      name.removeAttribute('data-flag');
      name.querySelector('.flag').remove();
    }
    part('ago').textContent = short(since(session));
    part('did').append(...did ? [did] : [], ...did && gained ? [' · '] : [], ...gained ? [Object.assign(make('b', `+${gained}`), { className: 'cm-up' })] : []);
    part('did').hidden = !did && !gained;
    if (wins.length) part('wins').append(...wins.map(winRow));
    else if (stat !== PLAYED && !PICTURES[stat]) part('wins').replaceWith(Object.assign(make('p', Object.assign(make('b', phrase(stat, earnedIn(session))), { className: 'cm-up' })), { className: 'did' }));
    else part('wins').remove();
    return row;
  };
  const noneShown = () => {
    if (day === null) return numbers.lately[numbers.stats.indexOf(stat)] ?? words.stats[stat].noneAtTheStart;
    const sums = sumsOn(stat, day);
    return sums.sum ? phrase(stat, sums) : words.nobodyThatDay[stat];
  };
  function tellTheLatest() {
    const feed = $('[data-cm-feed]');
    if (!feed) return;
    const rows = sessions.slice(0, most).flatMap((session, i) => {
      const isNewDay = session.ago !== sessions[i - 1]?.ago;
      return [...isNewDay ? [Object.assign(make('li', Object.assign(make('h3', atTheStart(dayName(session.ago))), { className: 'piu-eyebrow' })), { className: 'day' })] : [], late(session)];
    });
    feed.replaceChildren(...rows.length ? rows : [Object.assign(make('li', noneShown()), { className: 'cm-none' })]);
    offerMore($('[data-cm-later]'), sessions.length - most, SESSIONS_AT_ONCE, words.showMore);
  }

  function light(which, when = day) {
    [stat, day, most] = [which, when, SESSIONS_AT_ONCE];
    sessions = numbers.sessions.filter(session => sumOf(session) && (day === null || session.ago === day));
    home.toggleAttribute('data-cm-earned', stat !== PLAYED);
    offer();
    aim();
    tellTheLatest();
  }

  const rowAt = place => [...all('[data-cm-board="Combined"] .piu-board > .row:not(.pinned)')].find(row => row.querySelector('.place').textContent === count(place));
  const reached = row => {
    row.style.position = 'static';
    row.scrollIntoView({ block: 'center', behavior: smoothly() });
    row.style.position = '';
    row.dataset.lit = '';
    setTimeout(() => row.removeAttribute('data-lit'), LIT);
    row.querySelector('.open').focus({ preventScroll: true });
  };
  const showRow = async who => {
    const place = places[who]?.[0];
    if (!place) return;
    show(home, RANKING);
    if (!rowAt(place)) await server.invokeMethodAsync('Show', place);
    PIU.goTo(() => rowAt(place), reached);
  };
  const backToNow = () => {
    if ($('[data-cm-stats]')) PIU.lights.go($('[data-cm-stats]'), PLAYED);
    if (daysOf()) PIU.lights.go(daysOf(), null);
    light(PLAYED, null);
  };
  const pick = who => {
    const its = session => session.who === who;
    if (!sessions.some(its) && numbers.sessions.some(its)) backToNow();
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
  const askForMenus = () => {
    const bare = [...all('[data-cm-roster] > [data-cm-bare]:not([hidden])')].map(row => row.dataset.cmMember);
    if (bare.length && !isAway) void server.invokeMethodAsync('ComeNear', bare);
  };
  home.addEventListener('memberscame', askForMenus);
  home.addEventListener('dayshown', ({ detail }) => {
    light(stat, detail.to === null ? null : +detail.to);
    tell(0);
  });
  const turnTo = (link, e) => {
    const [tab] = [...tabsOf(home)].find(([, its]) => its.href === link.href) ?? [];
    const isUndrawn = tab === MEMBERS && !$('[data-cm-roster]');
    if (!tab || !PIU.isPlain(e) || (isUndrawn && isAway)) return;
    e.preventDefault();
    show(home, tab);
    if (isUndrawn) server.invokeMethodAsync('OpenMembers').catch(() => location.assign(link.href));
    if (link.closest('[data-cm-head]')) $('.piu-tabs').scrollIntoView({ block: 'start', behavior: smoothly() });
  };
  home.addEventListener('click', e => {
    const by = e.target.closest('button, a');
    if (by?.matches('.piu-tabs > a, [data-cm-head] a')) turnTo(by, e);
    else if (by?.matches('[data-cm-later]')) {
      const told = all('[data-cm-feed] > .one').length;
      most += SESSIONS_AT_ONCE;
      tellTheLatest();
      goOnFrom(all('[data-cm-feed] > .one')[told], e);
    } else if (by?.matches('[data-cm-step]')) tell(at + +by.dataset.cmStep);
    else if (by?.matches('[data-cm-row]')) void showRow(sessions[at].who);
    else if (by?.matches('.piu-board .open') && by.getAttribute('aria-expanded') !== 'true') askToOpen(by);
    else if (by?.matches('.piu-pager > a[href], .piu-board a.go') && PIU.isPlain(e) && !isAway) {
      e.preventDefault();
      server.invokeMethodAsync('Turn', +new URL(by.href).searchParams.get('Page')).catch(() => location.assign(by.href));
    }
  });
  hearOfTheLine = state => {
    if (!home.isConnected) return;
    isAway = state !== 'hide';
    if (isAway) return;
    all('.piu-board .open[aria-expanded="true"]').forEach(askToOpen);
    askForMenus();
  };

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
      if (isNew) backToNow(); else light(stat);
      at = sessions.findIndex(session => session.who === shows);
      makeRoom();
    }
    tell(at);
  }).observe(home, { attributes: true, attributeFilter: ['data-cm-numbers', 'data-cm-places'] });

  read();
  readPlaces();
  light(PLAYED);
  tell(0);
  home.dataset.cmReady = '';
}
