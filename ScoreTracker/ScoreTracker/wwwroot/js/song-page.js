const YOURS = '[data-sp-yours]', A_CHART = '[data-chart] > a.hit, a[data-chart]', A_WAY = '[data-sp-stays] a', A_PART = '.ap-part', A_FOLDER = '[data-sp-folders] a[href^="#"]', COMPARES = '[data-mp-compares] select';
let asked = 0, shown = location.href, folder = null;

const isWaitingForTheLine = () => document.documentElement.dataset.offline !== undefined;
function unpack(part) {
  const kept = part.querySelector(':scope > noscript'); if (!kept) return;
  kept.replaceWith(...(kept.firstElementChild ? kept : document.createRange().createContextualFragment(kept.textContent)).childNodes);
}
function openFolder(id) {
  const one = document.getElementById(id); if (!one) return; folder = id; unpack(one.querySelector(A_PART));
  for (const other of one.parentElement.querySelectorAll('.mp-folder')) other.hidden = other !== one;
  for (const link of one.parentElement.querySelectorAll(A_FOLDER)) if (link.hash === `#${id}`) link.setAttribute('aria-current', 'true'); else link.removeAttribute('aria-current');
}
function openPart(part) { part.previousElementSibling.querySelector('.piu-more').hidden = true; unpack(part); part.hidden = false; }

async function draw(address) {
  const mine = ++asked, answer = await fetch(address); if (mine !== asked) return true; if (!answer.ok) return false;
  const now = new DOMParser().parseFromString(await answer.text(), 'text/html').querySelectorAll(YOURS), here = document.querySelectorAll(YOURS); if (mine !== asked) return true; if (now.length !== here.length) return false;
  here.forEach((part, at) => part.replaceChildren(...now[at].childNodes)); shown = address;
  const other = document.querySelector('.mp-others > [aria-current]'), picker = document.querySelector(COMPARES); if (other && picker) picker.value = other.textContent; return true;
}
async function go(address) {
  folder = null;
  const isFocused = document.activeElement?.matches(A_WAY); if (!await draw(address)) { location.assign(address); return; }
  if (isFocused && document.activeElement === document.body) document.querySelector(`${A_WAY}[aria-current]`)?.focus({ preventScroll: true });
}

document.addEventListener('click', e => {
  const more = e.target.closest('[data-sp-more]');
  if (more) { const part = more.closest(A_PART).nextElementSibling; openPart(part); part.querySelector('a')?.focus({ preventScroll: true }); return; }
  const bar = e.target.closest(A_FOLDER); if (bar && PIU.isPlain(e)) { e.preventDefault(); openFolder(bar.hash.slice(1)); return; }
  const way = e.target.closest(A_WAY); if (!way || !PIU.isPlain(e)) return;
  e.preventDefault(); if (way.href === shown) return; history.pushState(null, '', way.href); go(way.href);
});
document.addEventListener('change', e => { if (e.target.matches(COMPARES)) [...document.querySelectorAll('.mp-others > a')].find(other => other.textContent === e.target.value)?.click(); });
addEventListener('popstate', () => { if (document.querySelector(A_WAY) && location.href !== shown) go(location.href); });

export function start(root, server) {
  root.closest('.sp').addEventListener('click', e => {
    const link = e.target.closest(A_CHART); if (!link || !PIU.isPlain(e) || isWaitingForTheLine()) return;
    e.preventDefault(); const { chart, mix } = link.closest('[data-chart]').dataset;
    server.invokeMethodAsync('Open', chart, mix ?? null, link.dataset.plays !== undefined, location.search).then(isOpen => { if (!isOpen) location.assign(link.href); });
  });
}

export async function drawYoursAgain() {
  const open = [...document.querySelectorAll(A_PART)].map(part => !part.hidden), kept = folder; await draw(location.href); if (kept) openFolder(kept);
  document.querySelectorAll(A_PART).forEach((part, at) => { if (open[at] && part.hidden) openPart(part); });
}
