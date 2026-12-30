import { bringTo } from './step-chart.js';

const LOW = .6, SHOWS = 260, AROUND = 8, TABS = '.cd-about > .piu-tabs > [role=tab]', CAME = '.piu-comment[data-came]';

const paneOf = about => { const body = about.closest('dialog').querySelector(':scope > .body'), column = about.parentElement; return getComputedStyle(column).overflowY === 'visible' ? body : column; };
const placeOf = (el, pane) => el.getBoundingClientRect().top - pane.getBoundingClientRect().top + pane.scrollTop;

export function bringUp(line) {
    const about = line?.closest('.cd-about');
    if (!about) return;
    const pane = paneOf(about), at = placeOf(about, pane);
    if (pane.scrollTop > at || at - pane.scrollTop > pane.clientHeight * LOW) pane.scrollTop = at;
    about.querySelector('.piu-boardbox > .top input[type=search]')?.focus({ preventScroll: true });
}

export function turnTo(about) {
    const pane = paneOf(about);
    pane.scrollTop = placeOf(about, pane);
    about.querySelector('.piu-tabs > [aria-selected=true]')?.focus({ preventScroll: true });
}

export const topOf = about => paneOf(about).scrollTop;

export function landAt(about, top, chart) {
    const dialog = about.closest('dialog');
    dialog.querySelectorAll(':scope > .body, :scope > .body > .column').forEach(pane => { pane.scrollTop = 0; });
    paneOf(about).scrollTop = top;
    (about.querySelector(`.like [data-chart="${chart}"] .name`) ?? dialog.querySelector('.titles > .piu-h2')).focus({ preventScroll: true });
}

export function comeTo(about, what) {
    const part = about.closest('dialog').querySelector(what);
    part?.scrollIntoView({ block: 'nearest' });
    part?.focus({ preventScroll: true });
}

export function goTo(steps, second) {
    bringTo(steps.querySelector('[data-stepchart]'), second);
}

export function landOn(talk, isToRead) {
    const came = talk.querySelector(CAME);
    if (!came) return;
    if (isToRead) came.focus({ preventScroll: true });
    const about = talk.closest('.cd-about'), seen = new ResizeObserver(() => {
        if (!came.offsetHeight) return;
        seen.disconnect();
        requestAnimationFrame(() => requestAnimationFrame(() => {
            const pane = paneOf(about), at = placeOf(about, pane), down = placeOf(came, pane) - at;
            if (down > 0 && down + came.offsetHeight < pane.clientHeight - AROUND) pane.scrollTop = at;
        }));
    });
    seen.observe(came);
}

document.addEventListener('click', e => {
    const tab = e.target.closest?.(TABS);
    if (!tab) return;
    const about = tab.closest('.cd-about'), pane = paneOf(about), at = placeOf(about, pane);
    if (pane.scrollTop < at && pane.getBoundingClientRect().bottom - tab.getBoundingClientRect().bottom < SHOWS) requestAnimationFrame(() => pane.scrollTo({ top: at, behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth' }));
});

document.addEventListener('songpicked', e => {
    const steps = e.target.closest('dialog')?.querySelector('.cd-steps [data-stepchart]');
    if (steps?.checkVisibility()) bringTo(steps, e.detail);
});
