const WAY_OUT = 'a[href]:not([target=_blank], [download]), [data-leaves]';
let dialog, home, way, wishes = 0;

const staysOnTheTool = link => !link.protocol.startsWith('http') || `${link.origin}${link.pathname}/`.toLowerCase().startsWith(home);

function answered(e) {
  if (e.target.closest('[data-to-key]')) {
    dialog.close();
    if (dialog.closest('[data-offline]')) e.preventDefault();
  }
  if (!e.target.closest('[data-gives-up]')) return;
  stop();
  setTimeout(() => way.click());
}

function pressed(e) {
  if (dialog.contains(e.target)) { answered(e); return; }
  const at = e.target.closest?.(WAY_OUT);
  if (!at || !PIU.isPlain(e) || at.matches('a') && staysOnTheTool(at)) return;
  e.preventDefault();
  e.stopImmediatePropagation();
  way = at;
  dialog.dataset.wish = `open ${++wishes}`;
}

function askTheBrowsersWay(e) {
  e.preventDefault();
  e.returnValue = '';
}

export function start(dialogId, tool) {
  [dialog, home] = [document.getElementById(dialogId), new URL(`${tool}/`, document.baseURI).href.toLowerCase()];
  document.addEventListener('click', pressed, true);
  addEventListener('beforeunload', askTheBrowsersWay);
}

export function stop() {
  document.removeEventListener('click', pressed, true);
  removeEventListener('beforeunload', askTheBrowsersWay);
}
