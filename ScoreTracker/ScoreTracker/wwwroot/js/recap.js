const deck = document.querySelector('.deck');
const slides = [...deck.querySelectorAll('.s')];
const life = document.querySelector('.life');
const steps = { ArrowDown: 1, PageDown: 1, ArrowRight: 1, ' ': 1, ArrowUp: -1, PageUp: -1, ArrowLeft: -1 };
const wheel = { at: 0, wentAt: 0, size: 0, most: 0, rises: 0, way: 0, isInside: false };
const ready = new Set();
const arrive = {};

let at = 0;
let isChoosing = false;
let turning = 0;

const isCalm = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const whenIdle = window.requestIdleCallback ?? (run => setTimeout(run, 50));
const nextFrame = () => new Promise(done => requestAnimationFrame(done));
const openSheets = () => [...document.querySelectorAll('dialog[open]')];
const wantedSheets = () => history.state?.sheets ?? [];
const waiting = address => document.querySelector(`[data-behind="${address.split('#')[0]}"]`);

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

function land(slide) {
    prepare(slide);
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

function show(address) {
    const kept = waiting(address);
    if (!kept) return;
    const sheet = built(kept).firstElementChild;
    for (const place of sheet.querySelectorAll('[data-copy]')) {
        place.append(built(document.querySelector(`[data-part="${place.dataset.copy}"]`)));
    }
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

function openTheWantedSheets() {
    const wanted = wantedSheets();
    const open = openSheets();
    open.slice(wanted.length).reverse().forEach(sheet => sheet.close());
    wanted.slice(open.length).forEach(show);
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

async function share(button) {
    const url = new URL(button.dataset.url, location).href;
    if (navigator.share && matchMedia('(pointer: coarse)').matches) {
        try {
            await navigator.share({ title: button.dataset.share, url });
            return;
        } catch (e) {
            if (e.name === 'AbortError') return;
        }
    }
    await copy(url, button);
    button.classList.add('did');
    setTimeout(() => button.classList.remove('did'), 2200);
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
    else if (e.key in steps) goOn(steps[e.key]);
    else return;
    e.preventDefault();
});

document.addEventListener('click', e => {
    const pressed = e.target.closest('[data-go="next"], [data-sheet], [data-close], [data-share]');
    if (!pressed) return;
    if ('close' in pressed.dataset) pressed.closest('dialog').close();
    else if ('share' in pressed.dataset) void share(pressed);
    else if ('go' in pressed.dataset) goTo(at + 1);
    else if (waiting(pressed.dataset.sheet)) {
        history.pushState({ sheets: [...wantedSheets(), pressed.dataset.sheet], from: slides[at].dataset.s }, '');
        show(pressed.dataset.sheet);
    }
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
        wheel.isInside = scrollsItself(e.target, Math.sign(e.deltaY));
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
    goOn(Math.sign(wheel.way));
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
openTheWantedSheets();
prepareTheRest();
