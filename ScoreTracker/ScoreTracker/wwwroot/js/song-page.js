const YOURS = '[data-sp-yours]', A_CHART = '[data-chart] > a.hit, a[data-chart]', A_WAY = '[data-sp-stays] a', A_PART = '.ap-part', A_FOLDER = '[data-sp-folders] a[href^="#"]', OTHERS = '.mp-others > a', PICKER = '[data-mp-compares] select';
let asked = 0, wanted = location.href, stands = wanted, folder = null;

const parts = () => [...document.querySelectorAll(A_PART)];
const isWaitingForTheLine = () => document.documentElement.dataset.offline !== undefined;
function unpack(part) {
  const packed = part.querySelector(':scope > noscript'); if (!packed) return;
  packed.replaceWith(...(packed.firstElementChild ? packed : document.createRange().createContextualFragment(packed.textContent)).childNodes);
}
function open(part) { unpack(part); part.hidden = false; part.getBoundingClientRect(); part.previousElementSibling.querySelector('.piu-more').hidden = true; }
function openFolder(id) {
  const one = document.getElementById(id), all = one?.parentElement; if (!one) return; folder = id; unpack(one.querySelector(A_PART));
  for (const other of all.querySelectorAll('.mp-folder')) other.hidden = other !== one;
  for (const link of all.querySelectorAll(A_FOLDER)) if (link.hash === `#${id}`) link.setAttribute('aria-current', 'true'); else link.removeAttribute('aria-current');
}

async function draw(address) {
  const mine = ++asked; wanted = address; const answer = await fetch(address); if (mine !== asked) return true; if (!answer.ok) return false;
  const now = new DOMParser().parseFromString(await answer.text(), 'text/html').querySelectorAll(YOURS), here = document.querySelectorAll(YOURS); if (mine !== asked) return true; if (now.length !== here.length) return false;
  const isTheSame = stands === address, wereOpen = isTheSame ? parts().map(part => !part.hidden) : [], kept = isTheSame ? folder : null;
  here.forEach((part, at) => part.replaceChildren(...now[at].childNodes)); stands = address; folder = null;
  if (kept) openFolder(kept); parts().forEach((part, at) => { if (wereOpen[at] && part.hidden) open(part); });
  const other = document.querySelector(`${OTHERS}[aria-current]`), picker = document.querySelector(PICKER); if (other && picker) picker.value = other.textContent; return true;
}
async function go(address) {
  const isFocused = document.activeElement?.matches(A_WAY); if (!await draw(address)) { location.assign(address); return; }
  if (isFocused && document.activeElement === document.body) document.querySelector(`${A_WAY}[aria-current]`)?.focus({ preventScroll: true });
}

function addressOf(way) {
  const key = way.closest('[data-sp-stays]').dataset.spStays; if (!key || stands === wanted) return way.href;
  const address = new URL(wanted), its = new URL(way.href).searchParams.get(key); if (its === null) address.searchParams.delete(key); else address.searchParams.set(key, its);
  address.searchParams.sort(); return address.href;
}

document.addEventListener('click', e => {
  const more = e.target.closest('[data-sp-more]');
  if (more) { const part = more.closest(A_PART).nextElementSibling; open(part); part.querySelector('a')?.focus({ preventScroll: true }); return; }
  const bar = e.target.closest(A_FOLDER); if (bar && PIU.isPlain(e)) { e.preventDefault(); openFolder(bar.hash.slice(1)); return; }
  const way = e.target.closest(A_WAY); if (!way || !PIU.isPlain(e)) return;
  e.preventDefault(); const address = addressOf(way); if (address === wanted) return; history.pushState(null, '', address); go(address);
});
document.addEventListener('change', e => { if (e.target.matches(PICKER)) [...document.querySelectorAll(OTHERS)].find(other => other.textContent === e.target.value)?.click(); });
PIU.onBack(() => { if (!document.querySelector(A_WAY)) return false; if (location.href !== wanted) go(location.href); return true; });

export function start(root, server) {
  root.closest('.sp').addEventListener('click', e => {
    const link = e.target.closest(A_CHART); if (!link || !PIU.isPlain(e) || isWaitingForTheLine()) return;
    e.preventDefault(); const { chart, mix } = link.closest('[data-chart]').dataset;
    server.invokeMethodAsync('Open', chart, mix ?? null, link.dataset.plays !== undefined, location.search).then(isOpen => { if (!isOpen) location.assign(link.href); });
  });
}

export const drawYoursAgain = () => draw(location.href);
