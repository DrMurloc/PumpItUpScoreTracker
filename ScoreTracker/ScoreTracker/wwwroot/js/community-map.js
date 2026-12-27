const HOME = '[data-cm]', WORLD = 'world', NOT_SET = 'not-set', PLAYED = 'Played', PASSES = 'Passes', PUMBILITY = 'Pumbility';
const EACH = 4200, EACH_DAY_AT_FIRST = 150, DAYS_AT_FIRST = 6, MOST_TOLD = 24, MOST_NEXT = 8, MOST_FACES = 6, MOST_HOMES = 7;
const MINUTE = 60, HOUR = 60 * MINUTE, DAY = 24 * HOUR, WEEK = 7 * DAY, FOUR_WEEKS = 4 * WEEK;
const NARROW = 960, ABOVE_THE_MENU = 8, UNDER_THE_BAR = 60;

const make = (tag, ...inside) => {
  const el = document.createElement(tag);
  el.append(...inside);
  return el;
};
const filled = (words, ...given) => words.split(/(\{\d\})/).filter(Boolean).map(part => /^\{\d\}$/.test(part) ? given[+part[1]] : part);
const inWords = (words, ...given) => filled(words, ...given).join('');
const either = ([one, many], n) => n === 1 ? one : many;
const atTheStart = words => words.charAt(0).toLocaleUpperCase() + words.slice(1);
const smoothly = () => PIU.calm() ? 'instant' : 'smooth';

function start(home) {
  const $ = what => home.querySelector(what), all = what => home.querySelectorAll(what), of = key => `[data-of="${CSS.escape(key)}"]`, cardOf = key => $(`[data-cm-card="${CSS.escape(key)}"]`);
  const map = $('[data-cm-map]'), stats = $('[data-cm-stats]'), days = $('[data-cm-days]'), now = $('[data-cm-now]'), tick = $('[data-cm-tick]'), words = JSON.parse(home.dataset.cmWords), isDark = !days;
  let numbers, groups, ahead, stat = PLAYED, ago = null, inside = home.dataset.cmInside ?? '', picked = '', at = 0, isHeld = PIU.calm(), isOpening = false;

  const read = () => {
    const { now, today, people, sessions, ...rest } = JSON.parse(home.dataset.cmNumbers);
    const everybody = people.map(([name, picture, id, country, state, isIn, lately], i) => ({ name, picture, to: id && `/Player/${id}`, isYou: i === rest.you, country, state, in: isIn, lately }));
    numbers = {
      ...rest, sessions: sessions.map(([by, at, upscores, sums, lines]) => ({ who: everybody[by], at, isLate: at > now - WEEK, ago: today - Math.floor(at / DAY), isFirst: upscores === null, upscores, sums, lines }))
    };
    groups = new Map(numbers.groups.map(group => [group.key, group]));
    ahead = Date.now() / 1000 - now;
  };
  const scope = () => groups.get(inside || WORLD);
  const count = n => n.toLocaleString(numbers.culture, { useGrouping: true });
  const dayName = isLong => PIU.lights.dayName(days, ago, isLong);

  const since = moment => Math.max(0, Date.now() / 1000 - ahead - moment);
  const short = seconds => {
    const [size, unit] = seconds < HOUR ? [words.minutes, MINUTE] : seconds < DAY ? [words.hours, HOUR] : seconds < WEEK ? [words.days, DAY] : [words.weeks, WEEK];
    return seconds < MINUTE ? words.justNow : inWords(size, Math.floor(seconds / unit));
  };
  const back = seconds => seconds < MINUTE ? words.justNow : inWords(words.ago, short(seconds));

  const sumsOf = (group, which = stat, when = ago) => {
    const moment = when === null ? group.now : group.days[when], [sum = 0, bright = 0, lit = 0, seen = 0, gained = 0] = moment && moment[numbers.stats.indexOf(which)] || [];
    return { sum, bright, lit, seen, gained };
  };
  const earnedIn = (session, which = stat) => {
    const sum = session.sums[numbers.stats.indexOf(which)];
    return which === PUMBILITY ? { sum: sum ? 2 : 0, gained: sum } : { sum, gained: 0 };
  };
  const figure = (which, { sum, gained }) => which === PLAYED ? count(sum) : `+${gained || count(sum)}`;
  const formOf = (which, { sum }) => sum === 1 ? words.stats[which].one : words.stats[which].many;
  const phrase = (which, sums) => inWords(formOf(which, sums), figure(which, sums));
  const inBold = (which, sums) => make('span', ...filled(formOf(which, sums), make('b', figure(which, sums))));
  const players = n => inWords(either(words.players, n), count(n));

  const isShining = key => {
    const { bright, lit } = sumsOf(groups.get(key));
    return ago === null ? bright + lit > 0 : bright > 0;
  };
  const placesIn = group => (group.inside ?? numbers.groups.filter(({ kind }) => kind === 'Country').map(({ key }) => key)).filter(key => key !== NOT_SET);

  function lede() {
    const group = scope(), sums = sumsOf(group), by = sums.bright + (ago === null ? sums.lit : 0);
    const form = words.lede[ago === null ? 'now' : ago === 0 ? 'today' : ago === 1 ? 'yesterday' : 'onADay'], date = ago > 1 ? [dayName(true)] : [];
    if (stat !== PLAYED) return sums.sum ? filled(form.earned, inBold(stat, sums), ...date, players(by)) : filled(form.none, words.stats[stat].noneAtTheStart, ...date);

    const places = placesIn(group).filter(isShining).length, said = [make('b', count(sums.bright)), ...ago === null ? [make('b', count(by))] : date];
    if (!places) return filled(either(form.played, sums.bright), ...said);
    return filled(either(form.playedIn, sums.bright), ...said, inWords(either(group.kind === 'Country' ? words.inStates : words.inCountries, places), count(places)));
  }

  function covers() {
    const place = make('b', scope().name);
    if (isDark) return inside ? [place] : [];
    if (inside) return [place, ', ', ago === null ? words.coversOf : dayName(false)];
    return [ago === null ? words.covers : atTheStart(dayName(true))];
  }

  function said(group) {
    const sums = sumsOf(group), { playedLately, playedThatDay, nobodyLately, lately, thatDay } = words.said;
    if (stat !== PLAYED) return inWords(ago === null ? lately : thatDay, sums.sum ? phrase(stat, sums) : words.stats[stat].none);
    if (ago === null && !sums.sum) return nobodyLately;
    return inWords(either(ago === null ? playedLately : playedThatDay, sums.sum), count(sums.sum));
  }

  function light(when = ago) {
    const most = group => stat === PLAYED ? 0 : sumsOf(group, stat, null).sum, isMade = ({ kind }) => kind === 'Community';
    const row = numbers.groups.filter(isMade).sort((a, b) => b.isYours - a.isYours || most(b) - most(a) || (b.last ?? 0) - (a.last ?? 0) || b.members - a.members);
    PIU.lights.places(map, [...row, ...numbers.groups.filter(group => !isMade(group))].map(group => {
      const sums = sumsOf(group), { bright, lit } = sumsOf(group, stat, when);
      return { of: group.key, figure: sums.sum ? figure(stat, sums) : null, words: said(group), bright, lit };
    }), stat !== PLAYED, ago !== null);
  }

  function offer() {
    const group = scope(), isOffered = which => which === PLAYED || which === stat || (ago === null ? sumsOf(group, which).sum > 0 : group.days.some((_, day) => sumsOf(group, which, day).sum > 0));
    PIU.lights.stats(stats, Object.fromEntries(numbers.stats.filter(isOffered).map(which => {
      const sums = sumsOf(group, which);
      return [which, sums.sum ? { figure: figure(which, sums), words: formOf(which, sums).replace('{0}', '').trim() } : { words: words.stats[which].bare }];
    })));
    PIU.lights.days(days, group.days.map((_, day) => {
      const sums = sumsOf(groups.get(picked) ?? group, stat, day);
      return { count: sums.sum, words: stat === PLAYED ? players(sums.sum) : sums.sum ? phrase(stat, sums) : words.stats[stat].none };
    }).reverse(), stat !== PLAYED);
  }

  const gainsOf = group => numbers.stats.filter(which => which !== PLAYED && sumsOf(group, which).sum).map(which => {
    const gain = inBold(which, sumsOf(group, which));
    gain.toggleAttribute('data-cm-on', which === stat);
    return gain;
  });

  const lastOfEach = sessions => sessions.filter((session, i) => sessions.findIndex(({ who }) => who === session.who) === i);
  const sessionsIn = (group, which = stat) => {
    const i = numbers.groups.indexOf(group);
    return lastOfEach(numbers.sessions.filter(session => (ago === null ? session.isLate : session.ago === ago) && earnedIn(session, which).sum && session.who.in.includes(i)));
  };
  const homeOf = session => {
    const { country, state } = session.who, home = numbers.groups[scope().kind === 'Country' ? state : country];
    return home && cardOf(home.key) ? home : null;
  };
  const leafOf = session => {
    const { country, state } = session.who, home = numbers.groups[state ?? country];
    return home?.inside ? NOT_SET : home?.key ?? '';
  };

  const copyOf = name => {
    const copy = $(`[data-cm-pool] [data-cm-pattern="${name}"]`).cloneNode(true);
    copy.removeAttribute('data-cm-pattern');
    return copy;
  };
  const faceOf = session => {
    const { name, picture } = session.who, face = copyOf('face');
    face.removeAttribute('style');
    face.dataset.letter = [...name].find(letter => /[\p{L}\p{N}]/u.test(letter))?.toUpperCase() ?? '?';
    face.setAttribute('aria-label', name);
    face.append(Object.assign(new Image(), { alt: '', src: picture }));
    return face;
  };

  function lineOf(group) {
    const { card, lede: { today, yesterday, onADay } } = words, { sum, bright } = sumsOf(group, PLAYED), number = make('b', count(sum));
    if (ago !== null) {
      if (sum) return filled(either([today, yesterday][ago]?.played ?? onADay.played, sum), number, ago > 1 && dayName(true));
      return ago > 1 ? filled(card.nobodyOn, dayName(true)) : [words.nobodyThatDay];
    }

    const last = group.last === null ? Infinity : since(group.last), [only, ...others] = sum === 1 ? sessionsIn(group, PLAYED) : [];
    if (only && !others.length) {
      const { name, to, lately } = only.who, who = Object.assign(make('b', name), { translate: false }), when = back(since(only.at));
      return to ? filled(card.litByIn, who, when, inWords(either(card.sessions, lately), lately)) : filled(card.litBy, who, when);
    }

    if (sum) {
      const line = bright ? filled(either(card.latelyAndToday, sum), number, make('b', count(bright))) : filled(either(card.lately, sum), number);
      return last < WEEK ? [...line, ' ', last < MINUTE ? card.lastJustNow : inWords(card.last, short(last))] : line;
    }

    return isDark ? [] : [last < FOUR_WEEKS ? inWords(card.lastSession, short(last)) : card.nextSession];
  }

  function draw(card) {
    const group = groups.get(card.dataset.cmCard), { cmZone: zone, cmCity: city } = card.dataset, fill = (name, ...inside) => card.querySelector(`[data-cm-${name}]`)?.replaceChildren(...inside);
    const time = zone && new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', timeZone: zone }).format();
    card.style.setProperty('--c', map.querySelector(of(group.key))?.style.getPropertyValue('--c') || 'var(--lit)');
    card.querySelector('[data-cm-shut]').hidden = !picked;
    fill('clock', ...zone ? [` · ${inWords(words.card.clock, time, city)}`] : []);
    fill('line', ...lineOf(group));
    fill('own', ...gainsOf(group));

    const sessions = sessionsIn(group), { seen } = sumsOf(group), faces = sessions.slice(0, MOST_FACES).map(session => {
      const face = make('span', faceOf(session), make('small', stat !== PLAYED ? figure(stat, earnedIn(session)) : ago === null ? short(since(session.at)) : ''));
      face.toggleAttribute('data-cm-today', session.ago === (ago ?? 0));
      return face;
    });
    fill('faces', ...faces.length > 1 || stat !== PLAYED ? faces : [], ...seen > MOST_FACES ? [make('b', `+${count(seen - MOST_FACES)}`)] : []);

    const homes = Object.entries(group.homes ?? {}).filter(([key]) => groups.get(key)?.parent === inside && cardOf(key)).sort(([, a], [, b]) => b - a);
    fill('homes', ...homes.length > 1 ? homes.slice(0, MOST_HOMES).map(([key, n]) => {
      const home = copyOf('home');
      home.dataset.cmVisit = key;
      home.setAttribute('aria-label', `${groups.get(key).name}, ${n}`);
      home.append(cardOf(key).querySelector('[data-cm-mark]').cloneNode(true), count(n));
      return home;
    }) : []);
  }

  const passed = ({ isFirst, sums, upscores }) => isFirst ? words.firstImport
    : [[words.newPasses, sums[numbers.stats.indexOf(PASSES)]], [words.upscores, upscores]].filter(([, n]) => n).map(([forms, n]) => inWords(either(forms, n), count(n))).join(' · ');
  const didOf = session => {
    const line = session.lines?.[stat], which = stat === PLAYED ? numbers.stats.find(each => each !== PLAYED && earnedIn(session, each).sum) : stat;
    if (line !== undefined) return copyOf(`line-${line}`).childNodes;
    if (stat === PLAYED && passed(session)) return [copyOf(PASSES), make('span', passed(session))];
    return which ? [copyOf([PUMBILITY, PASSES].includes(which) ? which : 'Titles'), make('span', make('b', phrase(which, earnedIn(session, which))))] : [];
  };

  function tell() {
    const sessions = ago === null && !picked && !isDark ? sessionsIn(scope()).slice(0, MOST_TOLD) : [], isTold = sessions.length > 0, next = $('[data-cm-next]');
    tick.hidden = !isTold;
    next.hidden = !isTold || inside !== '';
    if (!isTold) { PIU.lights.face(map, '', null); return; }

    at = (at + sessions.length) % sessions.length;
    const session = sessions[at], { name, to, isYou } = session.who, place = homeOf(session), part = what => tick.querySelector(what), who = part('[data-cm-name]'), from = part('[data-cm-visit]');
    if (to) who.href = to; else who.removeAttribute('href');
    who.querySelector('.name').textContent = name;
    who.querySelector('.piu-sign').hidden = !isYou;
    part('[data-cm-face]').replaceChildren(faceOf(session));
    part('[data-cm-ago]').textContent = back(since(session.at));
    part('[data-cm-from]').hidden = !place;
    [from.dataset.cmVisit, from.textContent] = [place?.key ?? '', place?.name ?? ''];
    part('[data-cm-did]').replaceChildren(...didOf(session));
    part('[data-cm-goes]').hidden = !isHeld;
    part('[data-cm-stops]').hidden = isHeld;
    PIU.lights.face(map, leafOf(session), faceOf(session));
    next.replaceChildren(...Array.from({ length: Math.min(MOST_NEXT, sessions.length - 1) }, (_, i) => sessions[(at + i + 1) % sessions.length]).map(one => {
      const row = copyOf('next');
      row.querySelector('[data-cm-face]').replaceChildren(faceOf(one));
      row.querySelector('b').textContent = one.who.name;
      row.querySelector('.from').textContent = stat === PLAYED ? homeOf(one)?.name ?? '' : phrase(stat, earnedIn(one));
      row.querySelector('small').textContent = short(since(one.at));
      return row;
    }));
  }

  function lookBack() {
    const then = $('[data-cm-then]'), gains = gainsOf(scope());
    then.hidden = ago === null || picked !== '' || inside !== '';
    if (then.hidden) return;
    then.querySelector('[data-cm-day]').textContent = atTheStart(dayName(true));
    then.querySelector('[data-cm-own]').replaceChildren(...gains.length ? gains : [words.nobodyThatDay]);
  }

  function show() {
    const on = picked || inside;
    home.toggleAttribute('data-cm-earned', stat !== PLAYED);
    all('[data-cm-card]').forEach(card => { card.hidden = card.dataset.cmCard !== on; });
    all('[data-cm-rank]').forEach(way => { way.hidden = way.dataset.cmRank !== (inside || WORLD); });
    if (on) draw(cardOf(on));
    $('[data-cm-covers]').replaceChildren(...covers());
    tell();
    if (isDark) return;
    lookBack();
    offer();
    $('[data-cm-lede]').replaceChildren(...lede());
    all('[data-cm-lit-of]').forEach(lit => {
      const sums = sumsOf(groups.get(lit.dataset.cmLitOf));
      lit.replaceChildren(...sums.sum ? [make('i'), figure(stat, sums)] : []);
    });
    all('[data-cm-disc]').forEach(disc => {
      const { bright, lit } = sumsOf(groups.get(disc.dataset.cmDisc));
      Object.assign(disc.dataset, { bright, lit });
      disc.toggleAttribute('data-earned', stat !== PLAYED);
    });
  }

  const redraw = () => { show(); light(); };
  const aloud = said => { $('[data-cm-aloud]').textContent = said; };
  const bringUp = () => {
    if (innerWidth >= NARROW) return;
    const menu = document.querySelector('.sh-slots')?.offsetHeight ?? 0, low = now.getBoundingClientRect().bottom - innerHeight + menu + ABOVE_THE_MENU;
    if (low > 0) scrollBy({ top: Math.min(low, map.getBoundingClientRect().top - UNDER_THE_BAR), behavior: smoothly() });
  };
  const turnTo = (level, key) => {
    const [wasInside, wasPicked] = [inside, picked];
    [inside, picked] = [level, key];
    if (level !== wasInside) {
      const address = new URL(location);
      if (level) address.searchParams.set('place', level); else address.searchParams.delete('place');
      history.replaceState(history.state, '', address);
      at = 0;
    }

    redraw();
    if (key ? key !== wasPicked : level !== wasInside) aloud(`${groups.get(key || level || WORLD).name}, ${said(groups.get(key || level || WORLD))}`);
    if (level === wasInside && key && key !== wasPicked) bringUp();
  };
  const goTo = (level, key) => { PIU.lights.go(map, `${level}\n${key}`); turnTo(level, key); };
  const visit = key => {
    const { kind, parent, inside: places } = groups.get(key);
    if (places) goTo(key, ''); else if (kind === 'Community') goTo(inside, key); else goTo(parent, key);
  };
  const press = (by, key) => {
    const was = inside, isFound = by.closest('.cm-onmap') !== null;
    visit(key);
    if (isFound || inside !== was && map.getBoundingClientRect().top < UNDER_THE_BAR) map.scrollIntoView({ block: 'start', behavior: smoothly() });
    if (!by.checkVisibility()) cardOf(picked || inside).querySelector('h2 > a, [data-cm-shut]').focus({ preventScroll: true });
  };

  map.addEventListener('lightpicked', ({ detail }) => turnTo(detail.inside ?? '', detail.to ?? ''));
  stats.addEventListener('lightpicked', ({ detail }) => { [stat, at] = [detail.to, 0]; redraw(); aloud($('[data-cm-lede]').textContent); });
  days?.addEventListener('dayshown', ({ detail }) => { ago = detail.to === null ? null : +detail.to; redraw(); });
  home.addEventListener('click', ({ target }) => {
    const by = target.closest('button'), { cmVisit: place, cmShut: shut, cmStep: step, cmGoes: goes, cmStops: stops } = by?.dataset ?? {};
    if (place) press(by, place);
    else if (shut !== undefined) {
      const button = map.querySelector(of(picked));
      goTo(inside, '');
      button.focus({ preventScroll: true });
    } else if (step) {
      [isHeld, at] = [true, at + +step];
      tell();
    } else if (goes !== undefined || stops !== undefined) {
      isHeld = goes === undefined;
      tell();
      tick.querySelector(isHeld ? '[data-cm-goes]' : '[data-cm-stops]').focus({ preventScroll: true });
    }
  });

  const changed = () => {
    const { turn } = numbers;
    read();
    if (numbers.turn.number === turn.number) { redraw(); return; }
    if (days) PIU.lights.go(days, null);
    ago = null;
    if (numbers.turn.to) visit(numbers.turn.to); else goTo(inside, '');
  };
  new MutationObserver(changed).observe(home, { attributes: true, attributeFilter: ['data-cm-numbers'] });

  const open = day => {
    isOpening = day >= 0 && !picked && !inside && ago === null && stat === PLAYED;
    light(isOpening ? day : ago);
    if (isOpening) setTimeout(open, EACH_DAY_AT_FIRST, day - 1);
  };

  read();
  show();
  open(isDark || PIU.calm() ? -1 : DAYS_AT_FIRST);
  const going = setInterval(() => {
    if (!home.isConnected) clearInterval(going);
    if (isHeld || PIU.calm() || document.hidden || tick.hidden || isOpening || now.matches(':hover') || now.contains(document.activeElement)) return;
    at++;
    tell();
  }, EACH);
}

PIU.arrives(HOME, start);
