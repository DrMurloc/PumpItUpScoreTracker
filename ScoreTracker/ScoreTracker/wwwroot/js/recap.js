const deck = document.querySelector('.deck');
const slides = [...deck.querySelectorAll('.s')];
const life = document.querySelector('.life');
const steps = { ArrowDown: 1, PageDown: 1, ArrowRight: 1, ' ': 1, ArrowUp: -1, PageUp: -1, ArrowLeft: -1 };
const wheel = { at: 0, wentAt: 0, size: 0, way: 0 };
const ready = new Set();
const arrive = {};

let at = 0;
let turning = 0;

const isCalm = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const whenIdle = window.requestIdleCallback ?? (run => setTimeout(run, 50));
const nextFrame = () => new Promise(done => requestAnimationFrame(done));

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

function prepare(slide) {
    if (ready.has(slide)) return;
    ready.add(slide);
    slide.style.contentVisibility = 'visible';
    for (const words of slide.querySelectorAll('[data-fit]')) {
        if (words.dataset.fit === 'box') fitBlock(words);
        else fitTitle(words);
    }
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
    const slide = slides[Math.min(slides.length - 1, Math.max(0, index))];
    deck.scrollTo({ top: slide.offsetTop, behavior: isJump || isCalm() ? 'instant' : 'smooth' });
}

function unread(step) {
    const slide = slides[at];
    const left = step > 0
        ? slide.offsetTop + slide.offsetHeight - deck.scrollTop - deck.clientHeight
        : deck.scrollTop - slide.offsetTop;
    return left > 4 ? left : 0;
}

function goOn(step) {
    const left = unread(step);
    if (!left) goTo(at + step);
    else deck.scrollBy({ top: step * Math.min(left, deck.clientHeight * .8), behavior: isCalm() ? 'instant' : 'smooth' });
}

addEventListener('keydown', e => {
    if (e.altKey || e.ctrlKey || e.metaKey || (e.key === ' ' && e.target.closest('button, a'))) return;
    if (e.key === 'Home') goTo(0, true);
    else if (e.key === 'End') goTo(slides.length - 1, true);
    else if (e.key in steps) goOn(steps[e.key]);
    else return;
    e.preventDefault();
});

document.addEventListener('click', e => {
    if (e.target.closest('[data-go="next"]')) goTo(at + 1);
});

deck.addEventListener('wheel', e => {
    const size = Math.abs(e.deltaY);
    if (e.ctrlKey || !size || unread(Math.sign(e.deltaY))) return;
    e.preventDefault();
    const isAnotherPush = e.timeStamp - wheel.at > 150
        || (e.timeStamp - wheel.wentAt > 600 && size >= 30 && size >= wheel.size);
    if (isAnotherPush) wheel.way = wheel.wentAt = 0;
    wheel.at = e.timeStamp;
    wheel.size = size;
    wheel.way += e.deltaY;
    if (wheel.wentAt || Math.abs(wheel.way) < 30) return;
    wheel.wentAt = e.timeStamp;
    goTo(at + Math.sign(wheel.way));
}, { passive: false });

document.addEventListener('touchstart', () => {}, { passive: true });

addEventListener('resize', async () => {
    turning++;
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
prepareTheRest();
