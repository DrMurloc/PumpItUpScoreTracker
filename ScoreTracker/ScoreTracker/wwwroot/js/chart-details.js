import { bringTo } from './step-chart.js';

const LOW = .6, SHOWS = 260, AROUND = 8, TABS = '.cd-about > .piu-tabs > [role=tab]', CAME = '.piu-comment[data-came]', WALKS = '.piu-walk[data-key]', HEADING = '.titles > .piu-h2';

const paneOf = about => { const body = about.closest('dialog').querySelector(':scope > .body'), column = about.parentElement; return getComputedStyle(column).overflowY === 'visible' ? body : column; };
const placeOf = (el, pane) => el.getBoundingClientRect().top - pane.getBoundingClientRect().top + pane.scrollTop;

document.addEventListener('click', e => { const way = e.target.closest?.('dialog[data-cd] a[data-closes]'); if (way && !e.defaultPrevented && PIU.isPlain(e)) way.closest('dialog').close(); });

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
    (about.querySelector(`.like [data-chart="${chart}"] .name`) ?? dialog.querySelector(HEADING)).focus({ preventScroll: true });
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

const walks = new WeakMap(), places = new WeakMap(), isAtTheTabs = (pane, at) => pane.scrollTop > 0 && pane.scrollTop >= at - 1;

const keepsUp = new ResizeObserver(seen => {
    for (const { target: lead } of seen) {
        const about = lead.closest('dialog[data-low]')?.querySelector('.cd-about'); if (!about) continue;
        const pane = paneOf(about), was = places.get(about), at = placeOf(about, pane); places.set(about, at);
        if (isAtTheTabs(pane, was)) pane.scrollTop += at - was;
    }
});

document.addEventListener('click', e => {
    const dialog = e.target.closest?.('dialog[data-cd]'), about = dialog?.querySelector('.cd-about'); if (!about) return;
    if (!e.target.closest(WALKS)) { walks.delete(dialog); return; }
    const pane = paneOf(about), at = document.activeElement;
    walks.set(dialog, { stays: isAtTheTabs(pane, placeOf(about, pane)), by: dialog.contains(at) ? at : null, back: at.matches(TABS) ? '.cd-about > .piu-tabs > [aria-selected=true]' : at.matches(WALKS) ? `${WALKS}:enabled` : HEADING });
});

let isLater = false;
PIU.arrives('.cd-about', about => {
    if (!isLater || !about.isConnected) return;
    const dialog = about.closest('dialog'), { stays = false, by, back } = walks.get(dialog) ?? {};
    for (const pane of dialog.querySelectorAll(':scope > .body, :scope > .body > .column')) { pane.style.overflowAnchor = stays ? 'none' : ''; pane.scrollTop = 0; }
    dialog.toggleAttribute('data-low', stays); keepsUp.disconnect();
    if (stays) { const pane = paneOf(about), at = placeOf(about, pane); places.set(about, at); pane.scrollTop = at; keepsUp.observe(dialog.querySelector('.cd-lead')); }
    if (by && (!by.isConnected || by.disabled)) (dialog.querySelector(back) ?? dialog.querySelector(HEADING)).focus({ preventScroll: true });
});
isLater = true;

document.addEventListener('songpicked', e => {
    const steps = e.target.closest('dialog')?.querySelector('.cd-steps [data-stepchart]');
    if (steps?.checkVisibility()) bringTo(steps, e.detail);
});
