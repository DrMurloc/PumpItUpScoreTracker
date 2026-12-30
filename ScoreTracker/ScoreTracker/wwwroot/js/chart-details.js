const LOW = .6;

const paneOf = about => { const body = about.closest('dialog').querySelector(':scope > .body'), column = about.parentElement; return getComputedStyle(column).overflowY === 'visible' ? body : column; };

export function bringUp(line) {
    const about = line?.closest('.cd-about');
    if (!about) return;
    const pane = paneOf(about), at = about.getBoundingClientRect().top - pane.getBoundingClientRect().top + pane.scrollTop;
    if (pane.scrollTop > at || at - pane.scrollTop > pane.clientHeight * LOW) pane.scrollTop = at;
    about.querySelector('.piu-boardbox > .top input[type=search]')?.focus({ preventScroll: true });
}
