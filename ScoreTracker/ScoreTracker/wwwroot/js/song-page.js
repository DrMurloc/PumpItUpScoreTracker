const YOURS = '[data-sp-yours]', A_CHART = '[data-chart] > a.hit, a[data-chart]', A_WAY = '[data-sp-stays] a', A_PART = '.ap-part';
let asked = 0, wanted = location.href;

const isWaitingForTheLine = () => document.documentElement.dataset.offline !== undefined;
const openParts = () => document.querySelectorAll(`${A_PART}:not([hidden])`).length;
function open(part) { part.hidden = false; part.getBoundingClientRect(); part.previousElementSibling.querySelector('.piu-more').hidden = true; }

async function draw(address) {
  const mine = ++asked; wanted = address; const page = await fetch(address).then(answer => answer.ok ? answer.text() : null).catch(() => null); if (mine !== asked) return true; if (page === null) return false;
  const now = new DOMParser().parseFromString(page, 'text/html').querySelectorAll(YOURS), here = document.querySelectorAll(YOURS); if (now.length !== here.length) return false;
  here.forEach((part, at) => part.replaceChildren(...now[at].childNodes)); return true;
}
async function go(address) {
  const isFocused = document.activeElement?.matches(A_WAY); if (!await draw(address)) { location.assign(address); return; }
  if (isFocused && document.activeElement === document.body) document.querySelector(`${A_WAY}[aria-current]`)?.focus({ preventScroll: true });
}

document.addEventListener('click', e => {
  const more = e.target.closest('[data-sp-more]');
  if (more) { const part = more.closest(A_PART).nextElementSibling; open(part); part.querySelector('a')?.focus({ preventScroll: true }); return; }
  const way = e.target.closest(A_WAY); if (!way || !PIU.isPlain(e)) return;
  e.preventDefault(); if (way.href === wanted) return; history.pushState(null, '', way.href); go(way.href);
});
PIU.onBack(() => { if (!document.querySelector(A_WAY)) return false; if (location.href !== wanted) go(location.href); return true; });

export function start(root, server) {
  root.closest('.sp').addEventListener('click', e => {
    const link = e.target.closest(A_CHART); if (!link || !PIU.isPlain(e) || isWaitingForTheLine()) return;
    e.preventDefault(); const { chart, mix } = link.closest('[data-chart]').dataset;
    server.invokeMethodAsync('Open', chart, mix ?? null, link.dataset.plays !== undefined, location.search).then(isOpen => { if (!isOpen) location.assign(link.href); });
  });
}

export async function drawYoursAgain() {
  const parts = openParts(); await draw(location.href);
  const all = document.querySelectorAll(A_PART); for (let at = openParts(); at < Math.min(parts, all.length); at++) open(all[at]);
}
