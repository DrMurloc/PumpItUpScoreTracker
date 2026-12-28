const CALM = matchMedia('(prefers-reduced-motion: reduce)');
let server, page, inside, shown, isDown = false;

document.addEventListener('components-reconnect-state-changed', e => { isDown = e.detail.state !== 'hide'; }, true);

const at = ({ pathname, hash }) => pathname + hash;
const opensHere = to => inside.includes(at(to)) || inside.includes(to.pathname);

const bringUp = (part, isAtOnce) => part.scrollIntoView({ block: 'start', behavior: isAtOnce || CALM.matches ? 'auto' : 'smooth' });

function settle(isArriving) {
  const map = page.querySelector('.piu-linemap');
  if (!map) return;
  const way = +getComputedStyle(map.querySelector('.rack')).getPropertyValue('--way'), underTheBar = parseFloat(getComputedStyle(map).scrollMarginTop);
  const line = map.querySelector('.strand[aria-current]')?.closest('.cell');
  if (way === 0 && (line || !isArriving)) bringUp(line ?? map.querySelector('.shows'), isArriving);
  if (way === 1 && !isArriving && map.getBoundingClientRect().top < underTheBar) bringUp(map);
}

async function turn(isByLine) {
  shown = location.href;
  await server.invokeMethodAsync('Turn', location.href);
  settle(false);
  const heading = isByLine && page.querySelector('.piu-linemap .shows .piu-h2');
  if (!heading) return;
  heading.tabIndex = -1;
  heading.focus({ preventScroll: true });
}

function pressed(e) {
  const link = e.target.closest('a[href]');
  if (isDown && link?.closest('.tp-asks')) e.preventDefault();
  if (isDown || !link || e.defaultPrevented || e.button || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || !opensHere(link)) return;
  e.preventDefault();
  if (link.href !== location.href) history.pushState(null, '', link.href);
  turn(!!link.closest('.piu-linemap'));
}

function wentBack() {
  if (location.href === shown) return false;
  if (isDown || !opensHere(location)) location.reload();
  else turn(false);
  return true;
}

export function start(toolPage, pageId, addresses) {
  [server, page, inside, shown] = [toolPage, document.getElementById(pageId), addresses, location.href];
  page.addEventListener('click', pressed);
  PIU.onBack(wentBack);
  settle(true);
  return Intl.DateTimeFormat().resolvedOptions().timeZone;
}

export function goTo(partId) {
  const part = document.getElementById(partId);
  bringUp(part);
  part.querySelector('button').focus({ preventScroll: true });
}

export function stop() {
  PIU.onBack(null);
}
