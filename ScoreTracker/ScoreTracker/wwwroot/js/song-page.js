const YOURS = '[data-sp-yours]', A_CHART = '[data-chart] > a.hit, a[data-chart]';
let asked = 0;

export function start(root, server) {
  root.closest('.sp').addEventListener('click', e => {
    const link = e.target.closest(A_CHART); if (!link || !PIU.isPlain(e) || document.documentElement.dataset.offline !== undefined) return;
    e.preventDefault(); const { chart, mix } = link.closest('[data-chart]').dataset;
    server.invokeMethodAsync('Open', chart, mix ?? null, link.dataset.plays !== undefined).then(isOpen => { if (!isOpen) location.assign(link.href); });
  });
}

export async function drawYoursAgain() {
  const mine = ++asked, answer = await fetch(location.href); if (!answer.ok) return;
  const now = new DOMParser().parseFromString(await answer.text(), 'text/html').querySelector(YOURS);
  if (now && mine === asked) document.querySelector(YOURS).replaceChildren(...now.childNodes);
}
