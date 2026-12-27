(() => {
  const OPENS = '[data-unfold], .piu-formula, .piu-code > pre, .piu-tablebox > .scroll', fit = new ResizeObserver(all => requestAnimationFrame(() => all.forEach(x => measure(x.target))));
  const measure = t => {
    if (t.getAttribute('aria-expanded') === 'true') return;
    const cut = t.scrollHeight > t.clientHeight + 1 || t.scrollWidth > t.clientWidth + 1, on = t.matches('[data-unfold]') ? { tabindex: 0, role: 'button', 'aria-expanded': false } : { tabindex: 0 };
    for (const name in on) if (cut) t.setAttribute(name, on[name]); else t.removeAttribute(name);
  };
  const flip = t => t.setAttribute('aria-expanded', String(t.getAttribute('aria-expanded') !== 'true'));
  document.addEventListener('click', e => { const t = e.target.closest?.('[data-unfold][aria-expanded]'); if (t && !String(getSelection())) flip(t); });
  document.addEventListener('keydown', e => { if ((e.key === 'Enter' || e.key === ' ') && e.target.matches?.('[data-unfold][aria-expanded]')) { e.preventDefault(); flip(e.target); } });
  new MutationObserver(all => all.forEach(({ type, target }) => { const t = (type === 'childList' ? target : target.parentElement)?.closest?.(OPENS); if (t) measure(t); })).observe(document, { subtree: true, characterData: true, childList: true });
  PIU.arrives(OPENS, t => { measure(t); fit.observe(t); });
  void document.fonts.ready.then(() => document.querySelectorAll(OPENS).forEach(measure));
})();
(() => {
  const TIME = 'time[data-as]', MINUTE = 6e4, QUARTER = 15 * MINUTE, HOUR = 36e5, HALF_A_DAY = 12 * HOUR, DAY = 864e5, WEEK = 7, IN_KOREAN = { AM: '오전', PM: '오후' };
  const made = {}, intl = (kind, language, how) => made[`${kind} ${language} ${JSON.stringify(how)}`] ??= new Intl[kind](language, how), two = n => String(n).padStart(2, '0');
  const twelve = new Intl.DateTimeFormat([], { hour: 'numeric' }).resolvedOptions().hour12;
  const startsWithZero = language => intl('DateTimeFormat', language, { timeStyle: 'short', timeZone: 'UTC' }).format(5 * HOUR)[0] === '0';
  const dayIn = (moment, zone) => intl('DateTimeFormat', 'sv', { timeZone: zone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(moment), yearIn = (moment, zone) => dayIn(moment, zone).slice(0, 4);

  const say = ({ at, as, until, ends, prefix, words, days: turns, language = 'en', zone }) => {
    const from = Date.parse(at), to = until ? Date.parse(until) : from, now = Date.now(); if (Number.isNaN(from)) return null;
    const english = language.startsWith('en'), code = english ? 'en-GB' : language, own = as === 'day' ? 'UTC' : zone;
    const asTheSiteDoes = text => text.replace(/\bhrs?\b\.?/, 'h').replace(/\bmins?\b\.?/, 'min').replace(/\bSept\b/g, 'Sep').split('–').map(part => part.trim()).join(' to ');
    const allKorean = text => text.replace(/\b[AP]M\b/g, half => IN_KOREAN[half]);
    const tidy = text => (english ? asTheSiteDoes(text) : language.startsWith('ko') ? allKorean(text) : text).split(/(\s(?:to|–|~)\s)/).map((part, i) => i % 2 ? part : part.replace(/ /g, '\u00a0')).join('');
    const date = how => { const written = intl('DateTimeFormat', code, { timeZone: own, ...how }); return tidy(until ? written.formatRange(from, to) : written.format(from)).replace(/\u00a0((?:오[전후]\u00a0)?\d{1,2}:\d{2})/, ' $1'); };
    const ago = (n, unit) => tidy(intl('RelativeTimeFormat', code, { numeric: 'auto', style: 'short' }).format(-n, unit));
    const still = (n, unit) => tidy(words.replace('{0}', unit ? intl('NumberFormat', code, { style: 'unit', unit, unitDisplay: unit === 'day' ? 'long' : 'short' }).format(n) : n));
    const day = { day: 'numeric', month: 'short' }, full = { ...day, year: 'numeric' }, clock = { hour: (english ? !twelve : startsWithZero(code)) ? '2-digit' : 'numeric', minute: '2-digit', hour12: english ? twelve : undefined };
    const exact = date(as === 'day' ? full : { ...full, ...clock }), thisYear = yearIn(now, zone), short = () => date([from, to].every(each => yearIn(each, own) === thisYear) ? day : full);
    const gone = now - from, rest = -gone, days = (Date.parse(dayIn(now, turns ?? own)) - Date.parse(dayIn(from, turns ?? own))) / DAY;
    let text, state, next = QUARTER - now % QUARTER;
    if (as === 'left') {
      const seconds = Math.ceil(rest / 1000), minutes = Math.floor(seconds / 60);
      if (rest <= 0) { text = ends || short(); state = 'over'; }
      else if (rest <= 2 * HOUR) { text = still(`${minutes < 60 ? minutes : `${Math.floor(minutes / 60)}:${two(minutes % 60)}`}:${two(seconds % 60)}`); state = rest < HOUR ? 'soon' : 'ticks'; next = rest % 1000 || 1000; }
      else if (rest <= 2 * DAY) { text = still(Math.floor(rest / HOUR), 'hour'); next = rest % HOUR || HOUR; }
      else { text = still(Math.floor(rest / DAY), 'day'); next = rest % DAY || DAY; }
    } else if (as === 'in-week' && gone > -MINUTE && days < WEEK) {
      const [justNow, minutes, hours, today, yesterday] = words.split('|');
      if (gone < MINUTE) { text = justNow; next = MINUTE - gone; }
      else if (gone < HOUR) { text = tidy(minutes.replace('{0}', Math.floor(gone / MINUTE))); next = MINUTE - gone % MINUTE; }
      else if (gone < HALF_A_DAY) { text = tidy(hours.replace('{0}', Math.floor(gone / HOUR))); next = HOUR - gone % HOUR; }
      else text = [today, yesterday][days] ?? intl('DateTimeFormat', code, { timeZone: turns, weekday: 'long' }).format(from).replace('-feira', '');
    } else if (as === 'ago' && !until && gone > -MINUTE && days < WEEK) {
      if (gone < MINUTE) { text = words; next = MINUTE - gone; }
      else if (gone < HOUR) { text = ago(Math.floor(gone / MINUTE), 'minute'); next = MINUTE - gone % MINUTE; }
      else if (gone < DAY) { text = ago(Math.floor(gone / HOUR), 'hour'); next = HOUR - gone % HOUR; }
      else text = ago(days, 'day');
    } else text = as === 'clock' ? date(clock) : as === 'date-time' ? exact : short();
    return { text: prefix && state !== 'over' ? prefix.replace(text.endsWith('.') ? /\{0\}\.?/ : '{0}', text) : text, exact, due: now + next, state };
  };

  const write = time => {
    const { as, until, ends, prefix, words, days } = time.dataset, said = say({ at: time.dateTime, as, until, ends, prefix, words, days, language: time.closest('[lang]')?.lang || undefined, zone: time.closest('[data-zone]')?.dataset.zone });
    if (!said) return Infinity;
    if (time.firstChild?.nodeType !== 3) time.textContent = said.text; else if (time.firstChild.data !== said.text) time.firstChild.data = said.text;
    if (said.exact === said.text) time.removeAttribute('title'); else time.title = said.exact;
    if (said.state) time.dataset.state = said.state; else time.removeAttribute('data-state');
    return said.due;
  };

  const due = new WeakMap(); let timer = 0, soonest = Infinity;
  const plan = at => { if (at >= soonest || document.hidden) return; soonest = at; clearTimeout(timer); timer = setTimeout(turn, Math.max(40, at - Date.now())); };
  const keep = time => { due.set(time, write(time)); plan(due.get(time)); };
  const turn = () => { soonest = Infinity; const now = Date.now(); document.querySelectorAll(TIME).forEach(time => { if ((due.get(time) ?? 0) <= now) keep(time); else plan(due.get(time)); }); };
  document.addEventListener('visibilitychange', turn);
  new MutationObserver(all => new Set(all.map(x => x.target)).forEach(each => { if (each.matches(TIME)) keep(each); }))
    .observe(document, { subtree: true, attributes: true, attributeFilter: ['datetime', 'data-as', 'data-until', 'data-ends', 'data-prefix', 'data-words'] });
  PIU.arrives(TIME, keep);
})();
