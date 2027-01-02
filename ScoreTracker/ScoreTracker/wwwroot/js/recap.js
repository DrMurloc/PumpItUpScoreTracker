const deck = document.querySelector('.deck');
const slides = [...deck.querySelectorAll('.s')];
const life = document.querySelector('.life');
const steps = { ArrowDown: 1, PageDown: 1, ArrowRight: 1, ' ': 1, ArrowUp: -1, PageUp: -1, ArrowLeft: -1 };
const climbs = { ArrowDown: 1, ArrowUp: -1, ' ': 1, PageDown: 6, PageUp: -6 };
const wheel = { at: 0, wentAt: 0, size: 0, most: 0, rises: 0, way: 0, isInside: false };
const ready = new Set();
const arrive = {};
const asked = new Map();

const goesOverAfter = 5_000;
const asksAgainAfter = 15_000;
const waitsForThePicture = 3_000;

let at = 0;
let isChoosing = false;
let turning = 0;
let climb = null;
let picture = null;
let lastChosen = null;

const isCalm = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const whenIdle = window.requestIdleCallback ?? (run => setTimeout(run, 50));
const nextFrame = () => new Promise(done => requestAnimationFrame(done));
const openSheets = () => [...document.querySelectorAll('dialog[open]')];
const wantedSheets = () => history.state?.sheets ?? [];
const hasAShareSheet = () => navigator.share && matchMedia('(pointer: coarse)').matches;
const waiting = address => document.querySelector(`[data-behind="${address.split('#')[0]}"]`);

function between(low, value, high) {
    return Math.min(high, Math.max(low, value));
}

function largest(low, high, tries, fits) {
    for (let i = 0; i < tries; i++) {
        const middle = (low + high) / 2;
        if (fits(middle)) low = middle;
        else high = middle;
    }
    return low;
}

function fitBlock(block) {
    block.style.fontSize = '';
    const style = getComputedStyle(block);
    const biggest = Number.parseFloat(style.fontSize);
    const room = block.clientHeight - Number.parseFloat(style.paddingTop) - Number.parseFloat(style.paddingBottom);
    const fits = size => {
        block.style.fontSize = size + 'px';
        const parts = [...block.children].map(part => part.getBoundingClientRect());
        const height = Math.max(...parts.map(part => part.bottom)) - Math.min(...parts.map(part => part.top));
        return height <= room + 1 && block.scrollWidth <= block.clientWidth + 1;
    };
    if (!fits(biggest)) fits(largest(biggest * .4, biggest, 8, fits));
}

function heightAllowed(title, style) {
    if (!style.maxHeight.endsWith('%')) return Number.parseFloat(style.maxHeight) || Infinity;
    title.style.height = '1e5px';
    const height = title.clientHeight;
    title.style.height = '';
    return height < 9e4 ? height : Infinity;
}

function fitTitle(title) {
    title.style.fontSize = title.style.fontStretch = '';
    const style = getComputedStyle(title);
    const lines = Number(title.dataset.fit);
    const biggest = Number.parseFloat(style.fontSize);
    const widest = Number.parseFloat(style.fontStretch);
    const narrowest = Math.min(widest, Number.parseFloat(style.getPropertyValue('--narrow')) || 62);
    const padding = Number.parseFloat(style.paddingTop) + Number.parseFloat(style.paddingBottom);
    const leading = Number.parseFloat(style.lineHeight) / biggest;

    title.style.fontSize = '1px';
    const height = title.clientHeight - padding;
    const room = Math.min(height > lines * leading + 4 ? height : Infinity, heightAllowed(title, style));
    title.style.height = 'auto';
    title.style.maxHeight = 'none';
    const fits = (size, stretch) => {
        title.style.fontSize = size + 'px';
        title.style.fontStretch = stretch + '%';
        return title.scrollWidth <= title.clientWidth + 1
            && title.offsetHeight - padding <= Math.min(room, lines * leading * size) + 1.5;
    };
    if (!fits(biggest, widest)) {
        if (fits(biggest, narrowest)) {
            fits(biggest, largest(narrowest, widest, 5, stretch => fits(biggest, stretch)));
        } else {
            const smallest = biggest * (fits(biggest * .2, narrowest) ? .2 : .08);
            fits(largest(smallest, biggest, 9, size => fits(size, narrowest)), narrowest);
        }
    }
    title.style.height = title.style.maxHeight = '';
}

function fit(place) {
    for (const words of place.querySelectorAll('[data-fit]')) {
        if (words.dataset.fit === 'box') fitBlock(words);
        else fitTitle(words);
    }
}

function prepare(slide) {
    if (ready.has(slide)) return;
    ready.add(slide);
    slide.style.contentVisibility = 'visible';
    fit(slide);
    if (slide === climb?.slide) climb.measure();
}

function prepareTheRest() {
    const next = slides.find(slide => !ready.has(slide));
    if (!next) return;
    whenIdle(() => {
        prepare(next);
        prepareTheRest();
    });
}

async function rest(slide) {
    await nextFrame();
    await Promise.allSettled(slide.getAnimations({ subtree: true }).map(animation => animation.finished));
    slide.classList.remove('in');
}

async function pictureOf(button) {
    try {
        const answer = await fetch(button.dataset.picture);
        const file = new File([await answer.blob()], 'piu-scores.png', { type: 'image/png' });
        return answer.ok && navigator.canShare?.({ files: [file] }) ? file : null;
    } catch {
        return null;
    }
}

async function haveThePictureReady(slide) {
    const button = slide.querySelector('[data-picture]');
    if (!button || picture || !hasAShareSheet()) return;
    picture = pictureOf(button);
    if (await picture) button.hidden = false;
}

function land(slide) {
    prepare(slide);
    void haveThePictureReady(slide);
    at = slides.indexOf(slide);
    [...life.children].forEach((bar, i) => {
        bar.classList.toggle('on', i < at);
        bar.classList.toggle('at', i === at);
    });
    if (!slide.classList.contains('wait')) return;
    slide.classList.replace('wait', 'in');
    arrive[slide.dataset.s]?.(slide);
    void rest(slide);
}

function goTo(index, isJump) {
    const slide = slides[index];
    if (!slide) return;
    const isAtOnce = isJump || isCalm();
    if (isAtOnce) at = index;
    deck.scrollTo({ top: slide.offsetTop, behavior: isAtOnce ? 'instant' : 'smooth' });
}

function unread(step) {
    const slide = slides[at];
    const left = step > 0
        ? slide.offsetTop + slide.offsetHeight - deck.scrollTop - deck.clientHeight
        : deck.scrollTop - slide.offsetTop;
    return left > 4 ? left : 0;
}

function scrollsItself(element, step) {
    for (let e = element; e && e !== deck; e = e.parentElement) {
        const left = step > 0 ? e.scrollHeight - e.clientHeight - e.scrollTop : e.scrollTop;
        if (left > 4 && /auto|scroll/.test(getComputedStyle(e).overflowY)) return true;
    }
    return false;
}

function built(kept) {
    const page = document.createElement('template');
    page.innerHTML = kept.innerHTML;
    return page.content;
}

function fill(place, partsIn) {
    if (!place.dataset.copy) return;
    const own = [...place.childNodes];
    const parts = place.dataset.copy.split(' ').map(name => built(partsIn.querySelector(`[data-part="${name}"]`)));
    const times = Number(place.dataset.times) || parts.length;
    for (let i = 0; i < times; i++) place.append(parts[i % parts.length].cloneNode(true));
    place.querySelector('[data-own]')?.append(...own);
    place.dataset.copy = '';
}

async function bring(address) {
    const place = new URL(location.href);
    place.searchParams.set('behind', address);
    try {
        const answer = await fetch(place);
        if (!answer.ok) return false;
        const came = document.createElement('template');
        came.innerHTML = await answer.text();
        const page = came.content.querySelector('[data-behind]');
        if (!page) return false;
        page.content.querySelectorAll('[data-copy]').forEach(copied => fill(copied, came.content));
        waiting(address)?.remove();
        document.body.append(page);
        return true;
    } catch {
        return false;
    }
}

function ask(address) {
    if (!asked.has(address)) asked.set(address, bring(address).finally(() => asked.delete(address)));
    return asked.get(address);
}

async function askFrom(place, address) {
    place.setAttribute('aria-busy', 'true');
    const isThere = await ask(address);
    place.removeAttribute('aria-busy');
    return isThere;
}

function show(address) {
    const kept = waiting(address);
    if (!kept) return;
    const sheet = built(kept).firstElementChild;
    sheet.querySelectorAll('[data-copy]').forEach(place => fill(place, document));
    sheet.querySelectorAll('[data-own]').forEach((row, i) => row.parentElement.style.setProperty('--n', Math.min(i, 16)));
    const [, choice] = address.split('#');
    const chosen = choice && sheet.querySelector(`input[value="${choice}"]`);
    if (chosen) chosen.checked = true;
    sheet.addEventListener('close', () => {
        sheet.remove();
        if (openSheets().length < wantedSheets().length) history.back();
    });
    document.body.append(sheet);
    sheet.showModal();
    sheet.focus({ preventScroll: true });
    fit(sheet);
    if (isCalm()) return;
    sheet.classList.add('in');
    void rest(sheet);
}

async function openTheWantedSheets() {
    const wanted = wantedSheets();
    const open = openSheets();
    open.slice(wanted.length).reverse().forEach(sheet => sheet.close());
    for (const address of wanted.slice(open.length)) {
        const before = history.state;
        if (!waiting(address)) await ask(address);
        if (history.state !== before) return;
        show(address);
    }
}

async function choose(door) {
    const address = door.dataset.sheet;
    const [before, step] = [history.state, climb?.open];
    lastChosen = address;
    if (!waiting(address) && !await askFrom(door, address)) return;
    if (history.state !== before || lastChosen !== address) return;
    history.pushState({ sheets: [...wantedSheets(), address], from: slides[at].dataset.s, step }, '');
    show(address);
}

async function showTheRest(button) {
    const list = button.closest('[data-list]');
    const place = [...button.closest('dialog').querySelectorAll('[data-list]')].indexOf(list);
    if (list.hasAttribute('aria-busy') || !await askFrom(list, button.dataset.whole)) return;
    const whole = built(waiting(button.dataset.whole)).querySelectorAll('[data-list]')[place];
    if (!list.isConnected || !whole) return;
    list.replaceWith(whole);
    fit(whole);
    whole.querySelector('[data-came]')?.focus({ preventScroll: true });
}

async function copy(words, button) {
    try {
        await navigator.clipboard.writeText(words);
    } catch {
        const field = document.createElement('textarea');
        field.value = words;
        field.style.cssText = 'position:fixed;opacity:0';
        button.after(field);
        field.select();
        document.execCommand('copy');
        field.remove();
    }
}

function again(button) {
    button.classList.remove('again');
    button.getBoundingClientRect();
    button.classList.add('again');
}

async function share(button) {
    const url = button.dataset.url && new URL(button.dataset.url, location).href;
    if (hasAShareSheet()) {
        const file = await Promise.race([picture, new Promise(done => setTimeout(done, waitsForThePicture))]);
        try {
            await navigator.share({ title: button.dataset.share, ...(file && { files: [file] }), ...(url && { url }) });
            return;
        } catch (e) {
            if (e.name === 'AbortError') return;
        }
    }
    if (!url) return;
    await copy(url, button);
    button.classList.add('did');
    setTimeout(() => button.classList.remove('did'), 2200);
}

function count(counter, lasts, waits) {
    const narrowOneIsIn = 12;
    const number = Number(counter.dataset.of);
    const [digits, marks] = ['.d', '.m'].map(kind => [...counter.querySelectorAll(kind)].reverse());
    const idOf = glyph => glyph.getAttribute('href').match(/^#rc-g(\d+)/);
    const places = digits.map(glyph => glyph.getAttribute('x') - (idOf(glyph)[1] === '49' ? narrowOneIsIn : 0));
    const from = performance.now() + waits;
    const turn = counter.turn = {};

    function light(glyph, id, isLit) {
        glyph.setAttribute('href', isLit ? `${id}-ink` : id);
        glyph.classList.toggle('z', !isLit);
    }

    function show(shown) {
        digits.forEach((glyph, place) => {
            const digit = Math.floor(shown / 10 ** place) % 10;
            light(glyph, `#rc-g${48 + digit}`, !place || shown >= 10 ** place);
            glyph.setAttribute('x', places[place] + (digit === 1 ? narrowOneIsIn : 0));
        });
        marks.forEach((glyph, group) => light(glyph, idOf(glyph)[0], shown >= 1_000 ** (group + 1)));
    }

    function step(now) {
        if (counter.turn !== turn) return;
        const done = between(0, (now - from) / lasts, 1);
        show(Math.round(number * (1 - (1 - done) ** 3)));
        if (done < 1) requestAnimationFrame(step);
    }

    show(0);
    requestAnimationFrame(step);
}

function screenOf(machine) {
    const screen = machine.querySelector('.scr');
    const second = screen.querySelector('label+label input');
    const countersOn = side => screen.querySelectorAll(`${side} .ct`);
    const turnOf = counter => counter.closest('li')?.style.getPropertyValue('--q');
    let isLeftAlone = true;

    function countOn(side) {
        countersOn(side).forEach(counter => count(counter, 360, 160 + 200 * (turnOf(counter) ?? 1)));
    }

    screen.addEventListener('click', () => { isLeftAlone = false; });
    screen.addEventListener('change', e => {
        isLeftAlone = false;
        screen.classList.add('did');
        if (!isCalm()) countOn(e.target === second ? '.two' : '.one');
    });

    return () => {
        countersOn(second ? '.one' : '.pn').forEach(counter => {
            const turn = turnOf(counter);
            if (turn) count(counter, 380, 300 + 220 * turn);
            else count(counter, 220, 700);
        });
        if (!second) return;
        let later = 0;
        const seen = new IntersectionObserver(([place]) => {
            clearTimeout(later);
            if (place.isIntersecting) later = setTimeout(goOver, goesOverAfter);
        }, { threshold: .6 });

        function goOver() {
            seen.disconnect();
            if (!isLeftAlone) return;
            second.checked = true;
            countOn('.two');
        }

        seen.observe(screen);
    };
}

function climbThrough(slide) {
    const toTheFirst = 30;
    const eachIs = 6.6;
    const seatsWithADoor = 11;
    const facesStayFor = 130;
    const gone = -.97;
    const one = selector => slide.querySelector(selector);
    const every = selector => [...slide.querySelectorAll(selector)];
    const number = (element, name) => Number(getComputedStyle(element).getPropertyValue(name));
    const [run, stage, title, beam, mark, lines, whoHasIt] = ['.run', '.stage', '.hd', '.beam', '.sc i', '.sc', '.all'].map(one);
    const [things, counts, people, kinds] = ['.st', '.ct', '.w', '.kinds button'].map(every);

    let steps = things;
    let open = -1;
    let wanted = null;
    let shown = new Set(things.filter(thing => thing.classList.contains('on')));
    let rem = 0;
    let furthest = 0;
    let rows = [];
    let openedAt = 0;
    let later = 0;

    const topOf = step => (step < 0 ? 0 : toTheFirst + step * eachIs) * rem;

    function goTo(step, isAtOnce) {
        run.scrollTo({ top: topOf(step), behavior: isAtOnce || isCalm() ? 'instant' : 'smooth' });
    }

    function light(row, name, from, people) {
        const lit = between(0, people - row.inFront, row.seats);
        return `--${name}:${lit};--${from}:${Math.floor((row.seats - lit) / 2)}`;
    }

    function seat(person, place) {
        if (place < 0) delete person.dataset.q;
        else person.dataset.q = place;
        if (place >= 0 && place < seatsWithADoor) person.dataset.sheet = person.dataset.page;
        else delete person.dataset.sheet;
    }

    function openStep(step) {
        const thing = steps[step];
        const { who, n, of, types, years } = (thing ?? stage).dataset;
        const everybody = { type: types, year: years }[stage.dataset.only] ?? n;
        const holders = Number(thing ? n : everybody);
        open = step;
        if (open === wanted) wanted = null;
        stage.classList.toggle('deep', step >= 0);
        counts.forEach((count, i) => count.classList.toggle('on', things[i] === thing));
        for (const row of rows) {
            const seats = `${light(row, 'k', 'z', holders)};${light(row, 'ka', 'za', Number(of ?? holders))}`;
            if (seats !== row.now) row.element.style.cssText = row.now = seats;
        }
        const seated = who.split(' ');
        people.forEach(person => seat(person, seated.indexOf(person.dataset.w)));
        beam.style.opacity = thing ? between(0, (8 - holders) / 5, 1) : 0;
        beam.style.setProperty('--wide', holders < 2 ? 1 : holders < 4 ? 1.7 : 2);
        one('.no .p0').textContent = Math.max(1, step + 1);
        one('.no .p1').textContent = steps.length;
        mark.style.setProperty('--at', things.indexOf(steps[Math.max(0, step)]));
        whoHasIt.disabled = !thing;
        if (thing) whoHasIt.dataset.sheet = thing.firstElementChild.dataset.sheet;
        else delete whoHasIt.dataset.sheet;
    }

    function move() {
        if (!rem) return;
        const top = run.scrollTop / rem;
        const at = top < toTheFirst ? top / toTheFirst - 1 : Math.min(steps.length - 1, (top - toTheFirst) / eachIs);
        const ofTheTitle = between(0, -at, 1).toFixed(3);
        const near = new Set(steps.filter((_, i) => i - at > gone && i - at < furthest));
        for (const thing of near) {
            const away = steps.indexOf(thing) - at;
            thing.style.setProperty('--set-d', away.toFixed(3));
            thing.style.setProperty('--set-u', ofTheTitle);
            thing.style.setProperty('--o', Math.max(0, 1 - Math.abs(away)).toFixed(3));
            thing.classList.add('on');
        }
        for (const thing of shown) if (!near.has(thing)) thing.classList.remove('on');
        shown = near;
        title.style.setProperty('--set-u', ofTheTitle);

        const step = between(-1, Math.round(at), steps.length - 1);
        if (step === open) return;
        clearTimeout(later);
        const wait = isCalm() ? 0 : facesStayFor - (performance.now() - openedAt);
        if (wait > 0) {
            later = setTimeout(move, wait);
            return;
        }
        openedAt = performance.now();
        openStep(step);
    }

    function measure() {
        rem = Number.parseFloat(getComputedStyle(document.documentElement).fontSize);
        furthest = number(slide, '--last');
        rows = every('.r').filter(row => row.offsetWidth)
            .map(element => ({ element, seats: number(element, '--c'), inFront: number(element, '--f'), now: '' }));
        goTo(open, true);
        openStep(open);
        move();
    }

    function only(kind) {
        if (stage.dataset.only === kind) delete stage.dataset.only;
        else stage.dataset.only = kind;
        kinds.forEach(button => button.setAttribute('aria-pressed', button.dataset.only === stage.dataset.only));
        steps = things.filter(thing => !stage.dataset.only || thing.dataset.k === stage.dataset.only);
        one('.len').style.setProperty('--n', steps.length);
        open = -1;
        measure();
    }

    function nearest(y) {
        const { top, height } = lines.getBoundingClientRect();
        if (y < top) return -1;
        const line = between(0, Math.floor((y - top) / height * things.length), things.length - 1);
        const yours = [0, -1, 1, -2, 2].map(away => things[line + away]).find(thing => steps.includes(thing) && thing.classList.contains('me'));
        const distance = thing => Math.abs(things.indexOf(thing) - line);
        return steps.indexOf(yours ?? steps.reduce((best, thing) => distance(thing) < distance(best) ? thing : best, steps[0]));
    }

    function headFor(step) {
        wanted = step;
        goTo(step);
    }

    function by(some) {
        const step = between(-1, (wanted ?? open) + some, steps.length - 1);
        if (!some || step === (wanted ?? open)) return false;
        headFor(step);
        return true;
    }

    const isBesideTheTitle = way => (wanted ?? open) === (way > 0 ? -1 : 0);

    run.addEventListener('scroll', move, { passive: true });
    run.addEventListener('scrollend', () => { wanted = null; });
    deck.addEventListener('scroll', () => {
        const isThere = Math.abs(run.getBoundingClientRect().top) < 2 || run.clientHeight > innerHeight + 4;
        run.style.pointerEvents = isThere ? '' : 'none';
    }, { passive: true });
    slide.addEventListener('click', e => {
        const [step, kind, gauge] = ['.st', '.kinds button', '.gg'].map(selector => e.target.closest(selector));
        if (step) headFor(steps.indexOf(step));
        if (kind) only(kind.dataset.only);
        if (gauge) headFor(nearest(e.clientY));
    });
    return { slide, by, isBesideTheTitle, measure, get open() { return things.indexOf(steps[wanted ?? open]); }, set open(step) { open = step; } };
}

function goFurther(step, things) {
    if (slides[at] !== climb?.slide || unread(step) || !climb.by(things)) goOn(step);
}

function goOn(step) {
    const left = unread(step);
    if (!left) goTo(at + step);
    else deck.scrollBy({ top: step * Math.min(left, deck.clientHeight * .8), behavior: isCalm() ? 'instant' : 'smooth' });
}

addEventListener('focusin', e => {
    isChoosing = e.target.matches('input:focus-visible');
});

addEventListener('keydown', e => {
    if (openSheets().length || e.altKey || e.ctrlKey || e.metaKey) return;
    if ((isChoosing && e.target.matches('input')) || (e.key === ' ' && e.target.closest('button, a'))) return;
    if (e.key === 'Home') goTo(0, true);
    else if (e.key === 'End') goTo(slides.length - 1, true);
    else if (e.key in steps) goFurther(steps[e.key], climbs[e.key]);
    else return;
    e.preventDefault();
});

document.addEventListener('click', e => {
    const pressed = e.target.closest('[data-go="next"], [data-sheet], [data-close], [data-share], [data-again], [data-whole]');
    if (!pressed) return;
    pressed.closest('.wall li')?.classList.add('lit');
    if ('close' in pressed.dataset) pressed.closest('dialog').close();
    else if ('share' in pressed.dataset) void share(pressed);
    else if ('again' in pressed.dataset) again(pressed);
    else if ('go' in pressed.dataset) goTo(at + 1);
    else if ('whole' in pressed.dataset) void showTheRest(pressed);
    else void choose(pressed);
});

addEventListener('popstate', openTheWantedSheets);

function isAnotherPush(now, size) {
    if (now - wheel.at > 150) return true;
    if (!wheel.wentAt || now - wheel.wentAt < 600) return false;
    return wheel.rises > 2 || (size >= 30 && size === wheel.most);
}

deck.addEventListener('wheel', e => {
    const size = Math.abs(e.deltaY);
    if (e.ctrlKey || !size) return;
    wheel.rises = size > wheel.size ? wheel.rises + 1 : 0;
    if (isAnotherPush(e.timeStamp, size)) {
        wheel.way = wheel.most = 0;
        const way = Math.sign(e.deltaY);
        wheel.isInside = scrollsItself(e.target, way) && !(slides[at] === climb?.slide && climb.isBesideTheTitle(way));
        wheel.wentAt = wheel.isInside ? e.timeStamp : 0;
    }
    wheel.at = e.timeStamp;
    wheel.size = size;
    wheel.most = Math.max(wheel.most, size);
    if (wheel.isInside) return;
    e.preventDefault();
    wheel.way += e.deltaY;
    if (wheel.wentAt || Math.abs(wheel.way) < 30) return;
    wheel.wentAt = e.timeStamp;
    goFurther(Math.sign(wheel.way), Math.sign(wheel.way));
}, { passive: false });

document.addEventListener('touchstart', () => {}, { passive: true });

addEventListener('resize', async () => {
    turning++;
    [slides[at], ...openSheets()].forEach(place => place.classList.remove('in'));
    openSheets().forEach(fit);
    ready.clear();
    prepare(slides[at]);
    goTo(at, true);
    await nextFrame();
    await nextFrame();
    goTo(at, true);
    turning--;
    if (turning) return;
    land(slides[at]);
    prepareTheRest();
});

async function askAgain() {
    if (document.visibilityState !== 'visible') return;
    try {
        const answer = await fetch(location.href, { cache: 'no-store' });
        const now = new DOMParser().parseFromString(await answer.text(), 'text/html').querySelector('.deck');
        if (answer.ok && now?.dataset.asksAgain !== deck.dataset.asksAgain) location.reload();
    } catch {
        return;
    }
}

function observe(margin, seen) {
    const observer = new IntersectionObserver(all => all.filter(one => one.isIntersecting).forEach(one => seen(one.target)),
        { root: deck, rootMargin: `${margin} 0px` });
    slides.forEach(slide => observer.observe(slide));
}

function typefaces() {
    const root = getComputedStyle(document.documentElement);
    return Promise.allSettled([['italic 900', '--T'], ['600', '--B'], ['700', '--B']]
        .map(([weight, family]) => document.fonts.load(`${weight} 1em ${root.getPropertyValue(family)}`)));
}

const machine = slides.find(slide => slide.dataset.s === 'numbers');
if (machine) arrive.numbers = screenOf(machine);
const set = slides.find(slide => slide.querySelector('.run'));
if (set) {
    climb = climbThrough(set);
    climb.open = history.state?.step ?? -1;
}
if (!isCalm()) slides.filter(slide => !slide.classList.contains('in')).forEach(slide => slide.classList.add('wait'));
if (slides.length > 1) life.innerHTML = '<i></i>'.repeat(slides.length);
await typefaces();
ready.clear();
observe('50%', prepare);
observe('-49.5%', slide => {
    if (!turning) land(slide);
});
slides.filter(slide => slide.classList.contains('in')).forEach(rest);
const cameFrom = slides.findIndex(slide => slide.dataset.s === history.state?.from);
if (cameFrom > 0) goTo(cameFrom, true);
void openTheWantedSheets();
prepareTheRest();
if ('asksAgain' in deck.dataset) {
    setInterval(askAgain, asksAgainAfter);
    document.addEventListener('visibilitychange', askAgain);
}
