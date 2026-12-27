let page;

function rememberTheRow({ target }) {
  const row = target.closest('a[href^="/Developers/"]')?.closest('.piu-listrow');
  if (row) history.replaceState(history.state, '', `${location.pathname}${location.search}#${row.id}`);
}

export function start(pageId, openRow) {
  page = document.getElementById(pageId);
  page.addEventListener('click', rememberTheRow);
  if (openRow) document.getElementById(openRow)?.scrollIntoView();
}

export const focus = part => page.querySelector(part)?.focus();
