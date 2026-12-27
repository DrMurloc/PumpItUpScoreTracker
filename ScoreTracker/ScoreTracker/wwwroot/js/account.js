const LIST = '/Account', wide = matchMedia('(min-width: 700px)');
const CONTROL = '.ac-pane :is(input:checked, input, select, button:not([data-undo])):not([inert] *)';
const CALM = matchMedia('(prefers-reduced-motion: reduce)');
const ONCE = '[data-for-good], [data-back], .ac-up', SOON = 400, NEAR = 40, ROOM = 14;
let server, sheet, first, open, visit, watches, lostLine, itsPlace, isUndone = false, isDeep = false, isTurnedMeanwhile = false, last = { at: -SOON };

const write = address => history.replaceState(history.state, '', address);
const goBackToTheList = () => history.replaceState({ ...history.state, ...(history.state?.piuDialog && { piuDialog: new URL(LIST, location).href }) }, '', LIST);
const isBehind = setting => !!setting && setting.row !== setting.name;
const heading = () => sheet.querySelector('.head .piu-h2');
const isNowhere = () => [document.body, sheet].includes(document.activeElement);
const inTheSheet = () => sheet.contains(document.activeElement) ? document.activeElement : null;

const wayTo = name => [...document.querySelectorAll(`[data-opens="${name}"], .ac-list [data-row="${name}"] .title`)].find(way => way.getClientRects().length > 0);

function pullUp() {
  const at = inTheSheet();
  if (!sheet.open) {
    write(LIST);
    sheet.showModal();
    PIU.step();
    at?.focus({ preventScroll: true });
  }
  write(open.address);
}

function layFlat() {
  const at = inTheSheet();
  if (sheet.open) {
    sheet.close();
    PIU.step();
    at?.focus({ preventScroll: true });
  }
  write(open?.isAsked ? open.address : LIST);
  open ??= first;
}

function turned() {
  isTurnedMeanwhile = !!sheet.querySelector('dialog[open]');
  if (isTurnedMeanwhile) return;
  if (wide.matches) layFlat();
  else if (open?.isAsked || inTheSheet() || sheet.querySelector('.ac-picker')) {
    open = { ...open, isAsked: true };
    pullUp();
  } else open = null;
  server.invokeMethodAsync('Turned', wide.matches, !!open);
}

async function closed() {
  if (wide.matches || !open) return;
  const { row } = open, was = visit;
  open = null;
  goBackToTheList();
  wayTo(row)?.focus({ preventScroll: true });
  await Promise.allSettled(sheet.getAnimations().map(fade => fade.finished));
  if (!open) server.invokeMethodAsync('Closed', was);
}

function keepTheLostLineIn(dialog) {
  if (dialog ? lostLine.parentElement === dialog : !lostLine.popover) return;
  lostLine.popover = null;
  if (!dialog) {
    document.body.insertBefore(lostLine, itsPlace);
    return;
  }

  dialog.append(lostLine);
  lostLine.popover = 'manual';
  lostLine.showPopover();
}

function showTheLostLineOnTop() {
  keepTheLostLineIn(lostLine.className ? [...document.querySelectorAll('dialog:modal')].at(-1) : null);
}

function goOnAfterABox() {
  if (isTurnedMeanwhile) turned();
  showTheLostLineOnTop();
}

function dress([{ oldValue, target }]) {
  if (!oldValue) return;
  const { mix } = target.dataset;
  document.body.dataset.mix = mix;
  document.body.className = document.body.className.replace(/\btheme-[\w-]+/, `theme-${mix}`);
  for (const part of document.querySelectorAll('.piu-page[data-mix]')) part.dataset.mix = mix;
}

function goOnAfterUndo() {
  if (!isUndone || sheet.querySelector('[data-undo]')) return;
  isUndone = false;
  sheet.querySelector(CONTROL)?.focus({ preventScroll: true });
}

function goOnWithoutWhatWasPressed(changes) {
  const gone = part => changes.flatMap(({ removedNodes }) => [...removedNodes]).find(each => each.matches?.(part));
  if (!open || !isNowhere()) return;
  let next = null;
  if (gone('.ac-pane')) next = wide.matches && !isDeep ? wayTo(open.name) : heading();
  else if (gone('.ac-step')) next = sheet.querySelector('.ac-step h3[data-starts], .ac-step [data-starts] input') ?? heading();
  else if (gone('.ac-you')) next = sheet.querySelector('.ac-picker h3');
  else if (gone('.ac-picker, [data-auto]')) next = sheet.querySelector('.ac-avatar .piu-btn');
  else if (gone('.ac-ask')) next = sheet.querySelector('.ac-cards input:checked') ?? heading();
  else if (gone('.ac-seat, .piu-notice')) next = sheet.querySelector('.ac-seat :is(select, button)') ?? heading();
  else if (gone('[data-for-good]')) next = sheet.querySelector('.ac-arm input') ?? heading();
  else if (gone('[data-more]')) next = sheet.querySelectorAll('.ac-every .title')[gone('[data-more]').dataset.more];
  next?.focus({ preventScroll: true });
}

const howToMove = () => CALM.matches ? 'auto' : 'smooth';
const whatScrolls = () => wide.matches ? window : sheet.querySelector(':scope > .body');
const windowOfTheSetting = () => sheet.querySelector('.ac-window');

function bringUp(question) {
  const behavior = howToMove();
  if (!question.matches('[data-from-the-top]')) {
    question.scrollIntoView({ block: 'nearest', behavior });
    return;
  }

  whatScrolls().scrollTo({ top: 0, behavior });
  if (document.activeElement.closest('.ac-every')) question.querySelector('h3').focus({ preventScroll: true });
}

function moveOutFromUnderTheWindow(part) {
  const hidden = windowOfTheSetting().getBoundingClientRect().bottom + ROOM - part.getBoundingClientRect().top;
  if (hidden > 0) whatScrolls().scrollBy({ top: -hidden, behavior: howToMove() });
}

function showThePicker(changes) {
  for (const { addedNodes, removedNodes } of changes) {
    for (const added of addedNodes) if (added.matches?.('.ac-picker')) {
      moveOutFromUnderTheWindow(added);
      added.querySelector('input[type=search]').addEventListener('focus', ({ target }) => moveOutFromUnderTheWindow(target));
    }
    for (const gone of removedNodes) if (gone.matches?.('.ac-picker')) windowOfTheSetting().scrollIntoView({ block: 'nearest', behavior: howToMove() });
  }
}

function showTheQuestion(changes) {
  for (const { addedNodes } of changes) for (const added of addedNodes) if (added.matches?.('.ac-ask, .ac-step[data-from-the-top]')) bringUp(added);
}

function countOnce(press) {
  const { timeStamp: at, clientX: x, clientY: y } = press, was = last;
  last = { at, x, y };
  const isTheSameHand = press.detail === 0 || Math.hypot(x - was.x, y - was.y) <= NEAR;
  if (at - was.at >= SOON || !isTheSameHand || !press.target.closest?.(ONCE)) return;
  press.preventDefault();
  press.stopImmediatePropagation();
}

export function start(account, pageId, sheetId, usual, asked) {
  server = account;
  first = usual;
  sheet = document.getElementById(sheetId);
  sheet.addEventListener('close', closed);
  sheet.addEventListener('click', e => {
    isUndone ||= !!e.target.closest('[data-undo]');
    if (e.target.closest('a[href]:not([target])')) keepTheLostLineIn(null);
  });
  document.addEventListener('click', countOnce, true);
  wide.addEventListener('change', turned);
  watches = [new MutationObserver(dress), new MutationObserver(goOnAfterUndo), new MutationObserver(goOnWithoutWhatWasPressed), new MutationObserver(showTheQuestion), new MutationObserver(showThePicker)];
  watches[0].observe(document.getElementById(pageId), { attributeFilter: ['data-mix'], attributeOldValue: true });
  for (const watch of watches.slice(1)) watch.observe(sheet, { subtree: true, childList: true });
  const line = document.getElementById('components-reconnect-modal');
  if (line && !line.popover) [lostLine, itsPlace] = [line, line.nextSibling];
  watches.push(new MutationObserver(goOnAfterABox), new MutationObserver(showTheLostLineOnTop));
  watches.at(-2).observe(sheet, { subtree: true, attributeFilter: ['open'] });
  watches.at(-1).observe(lostLine, { attributeFilter: ['class'] });
  isTurnedMeanwhile = false;
  visit = 0;
  open = asked ? { ...asked, isAsked: true } : wide.matches ? first : null;
  isDeep = isBehind(open);
  if (asked && !wide.matches) pullUp();
  return wide.matches;
}

export function show(setting) {
  isDeep = isBehind(open) || isBehind(setting);
  open = { ...setting, isAsked: true };
  visit = setting.visit;
  if (wide.matches) {
    write(open.address);
    if (sheet.getBoundingClientRect().top < 0) scrollTo({ top: 0 });
  } else {
    pullUp();
    sheet.querySelector(':scope > .body').scrollTop = 0;
  }
}

export function wear(name, picture) {
  const menu = document.querySelector('.sh-bar [data-panel=own]'), face = document.querySelector('.sh-bar [data-panel=face]');
  if (!menu || !face) return;
  menu.setAttribute('aria-label', name);
  face.setAttribute('aria-label', name);
  for (const words of menu.querySelector('[data-own] > span:not(.piu-face)').childNodes) if (words.nodeType === Node.TEXT_NODE && words.nodeValue.trim()) words.nodeValue = name;
  if (picture) for (const shown of document.querySelectorAll('.sh-bar :is([data-panel=own], [data-panel=face]) .piu-face > img')) shown.src = picture;
}

export function stop() {
  document.removeEventListener('click', countOnce, true);
  wide.removeEventListener('change', turned);
  for (const watch of watches) watch.disconnect();
}
