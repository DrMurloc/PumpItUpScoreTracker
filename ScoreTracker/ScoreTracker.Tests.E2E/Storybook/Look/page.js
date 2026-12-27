window.look = (() => {
  const STAGE = '.ex-stage, .duo-stage, .play-stage, [data-stage]';
  const OPEN = ':modal, :popover-open';
  const CONTROL = 'a[href], button, input:not([type=hidden]), select, textarea, summary, [role=button], [role=link], [role=slider], [role=switch], [role=option]';
  const PRESSED = `${CONTROL}, [tabindex]`;
  const LETTER = 10.9, FINGER = 24;

  const all = (selector, root = document) => [...root.querySelectorAll(selector)];
  const frames = async many => { while (many--) await new Promise(requestAnimationFrame); };
  const cut = (text, most) => text.length > most ? `${text.slice(0, most)}…` : text;
  const shown = element => element.checkVisibility({ visibilityProperty: true });
  const off = element => element.closest(':disabled, [aria-disabled=true], [inert][aria-busy=true]') || element.closest('label')?.control?.disabled;
  const put = css => { const style = document.createElement('style'); style.textContent = css; document.head.append(style); return style; };
  const openBox = () => all(':modal, :popover-open:not([popover=manual])').at(-1);
  const range = document.createRange();
  const linesOf = text => { range.selectNodeContents(text); return [...range.getClientRects()].filter(line => line.width > 1 && line.height > 1); };
  const wordsOf = element => [...element.childNodes].filter(node => node.nodeType === 3 && node.data.trim());
  const isGone = element => !element.checkVisibility() && getComputedStyle(element).display !== 'contents';

  const name = element => {
    const tag = cut(element.cloneNode(false).outerHTML.replace(/\s+/g, ' ').replace(/<\/[\w-]+>$/, ''), 160);
    const words = cut((element.textContent ?? '').replace(/\s+/g, ' ').trim(), 40);
    const under = element.closest('section[id]')?.querySelector('h2')?.firstChild.textContent;
    return tag + (words && ` “${words}”`) + (under ? `, under “${under}”` : '');
  };

  const settled = async () => {
    const box = openBox();
    all('[popovertarget]').find(button => button.popoverTargetElement === box)?.scrollIntoView({ block: 'center', behavior: 'instant' });
    await frames(3);
    await Promise.race([frames(60), Promise.allSettled(all(OPEN).flatMap(open => open.getAnimations({ subtree: true })).map(move => move.finished))]);
  };
  const hasItsAnswer = picker => picker.dataset.found === picker.querySelector('[role=combobox]').value;
  const notUpYet = () => all('.live').filter(live => live.matches('[aria-busy]') || (live.closest('[data-begins]') && !all('.piu-picker', live).every(hasItsAnswer)));
  const ready = async patience => {
    put('*, *::before, *::after { transition: none !important; animation: none !important; content-visibility: visible !important } #examples, #api, .code[hidden] { display: block !important } .code-pane:has(code:empty) { display: none }');
    const until = performance.now() + patience;
    while (notUpYet().length && performance.now() < until) await frames(1);
    await document.fonts.ready;
    if (document.querySelector(OPEN)) await settled();
    return notUpYet().map(live => `a live example never came up: ${name(live)}`);
  };
  const setAsideOtherMixes = () => {
    const aside = document.createElement('div');
    for (const mix of all('.in-mix').filter(isGone)) aside.append(...mix.childNodes);
  };

  const remembered = [];
  const remember = work => {
    const known = new Map();
    remembered.push(known);
    return key => { if (!known.has(key)) known.set(key, work(key)); return known.get(key); };
  };
  let drawnParts, firstIn, lastIn;
  const laidOut = () => {
    remembered.forEach(known => known.clear());
    [drawnParts, firstIn, lastIn] = [[], new Map([[document.body, 0]]), new Map()];
    const walk = element => {
      for (const part of element.children) {
        if (isGone(part)) continue;
        firstIn.set(part, drawnParts.push(part));
        walk(part);
        lastIn.set(part, drawnParts.length);
      }
    };
    walk(document.body);
  };
  const partsIn = root => firstIn.has(root) ? drawnParts.slice(firstIn.get(root), lastIn.get(root)) : [];
  const isShown = remember(shown), textIn = remember(wordsOf), lines = remember(linesOf), edges = remember(element => element.getBoundingClientRect());
  const flow = remember(element => { const { overflowX, position } = getComputedStyle(element); return { overflowX, position }; });

  const told = new Set();
  const cuts = element => flow(element).overflowX !== 'visible';
  const scrolls = element => /auto|scroll/.test(getComputedStyle(element).overflowX);
  const isCutIn = (root, element) => {
    for (let up = element.parentElement; up !== root; up = up.parentElement) if (cuts(up)) return true;
    return false;
  };
  const reach = remember(element => {
    const box = edges(element), words = cuts(element) ? [] : textIn(element).flatMap(lines), every = [box, ...words];
    return box.width || words.length ? { left: Math.min(...every.map(each => each.left)), right: Math.max(...every.map(each => each.right)) } : null;
  });
  const beyond = (root, left, right) => {
    let most = 0, who = null;
    for (const element of partsIn(root)) {
      const own = reach(element), by = own && Math.max(own.right - right, left - own.left);
      if (!own || by <= most || told.has(element) || !isShown(element) || element.closest('svg *, .piu-hide, [data-bleeds]')) continue;
      const open = element.closest(OPEN);
      if ((open && open !== root && root.contains(open)) || isCutIn(root, element)) continue;
      most = by;
      who = element;
    }
    told.add(who);
    return who ? [name(who)] : [];
  };
  const outsideItsBox = (box, as) => {
    const { left, right, top, bottom } = edges(box), tooHigh = box.matches(':modal') && (top < -1 || bottom > innerHeight + 1);
    const out = !told.has(box) && (tooHigh || left < -1 || right > document.documentElement.clientWidth + 1);
    if (out) told.add(box);
    const panes = [box, ...partsIn(box).filter(pane => scrolls(pane) && (pane.tabIndex < 0 || pane.scrollHeight > pane.clientHeight + 1))];
    return [...out ? [`sticks out of the window${as}: ${name(box)}`] : [], ...panes.flatMap(pane => {
      const edge = edges(pane);
      return beyond(pane, edge.left - 2, edge.right + 2).map(who => `sticks out of the box that is open${as}: ${who}`);
    })];
  };

  const endsSoftly = (frame, element) => {
    const { textOverflow, display, maskImage } = getComputedStyle(frame);
    if (maskImage !== 'none') return true;
    if (textOverflow !== 'ellipsis' || /flex|grid/.test(display)) return false;
    for (let up = element; up !== frame; up = up.parentElement) if (!getComputedStyle(up).display.startsWith('inline')) return false;
    return true;
  };
  const hasGround = (element, pseudo) => {
    const { backgroundColor, backgroundImage, boxShadow, borderWidth } = getComputedStyle(element, pseudo);
    return backgroundColor !== 'rgba(0, 0, 0, 0)' || backgroundImage !== 'none' || boxShadow !== 'none' || /[1-9]/.test(borderWidth);
  };
  const howTheyEnd = (element, lines) => {
    let seen = lines, placed = false;
    for (let box = element; seen.length && box !== document.body; box = box.parentElement) {
      const edge = edges(box), { overflowX, position } = flow(box), isOut = line => line.right > edge.right + 2 || line.left < edge.left - 2;
      if (overflowX !== 'visible') {
        if (scrolls(box) || edge.width < 4) return null;
        seen = seen.filter(line => line.bottom > edge.top && line.top < edge.bottom);
        if (seen.some(isOut) && !endsSoftly(box, element)) return 'are cut off';
        seen = seen.map(({ left, right, top, bottom }) => ({ left: Math.max(left, edge.left), right: Math.min(right, edge.right), top, bottom }));
      } else if (!placed && seen.some(isOut) && hasGround(box)) {
        return 'run out of their box';
      }
      if (box.matches(OPEN)) return null;
      placed ||= /absolute|fixed/.test(position);
    }
    return null;
  };
  const wordsOutOfPlace = as => partsIn(document.body).flatMap(element => {
    const words = textIn(element);
    if (!words.length || told.has(element) || !isShown(element) || element.closest('.piu-hide, [data-bleeds], [inert][aria-hidden=true]')) return [];
    const end = howTheyEnd(element, words.flatMap(lines));
    if (end) told.add(element);
    return end ? [`its words ${end}${as}: ${name(element)}`] : [];
  });

  const outside = as => [
    ...all(STAGE).flatMap(stage => {
      const { left, right } = edges(stage);
      return beyond(stage, left - 2, right + 2).map(who => `sticks out of its example${as}: ${who}`);
    }),
    ...all(OPEN).flatMap(box => outsideItsBox(box, as)),
    ...beyond(document.body, -Infinity, document.documentElement.clientWidth + 1).map(who => `sticks out of the window${as}: ${who}`),
    ...wordsOutOfPlace(as)
  ];
  const widths = async narrowed => {
    const found = outside('');
    if (!narrowed) return found;
    const page = document.documentElement, was = page.dataset.view;
    page.dataset.view = 'phone';
    await frames(2);
    laidOut();
    found.push(...outside(' when it is as wide as a phone'));
    page.dataset.view = was;
    return found;
  };

  const isDrawn = element => {
    const { width, height } = edges(element);
    if (width < 1 || height < 1) return false;
    return element.matches('img, svg, canvas, video, input, select, textarea, progress, meter') || hasGround(element)
      || ['::before', '::after'].some(pseudo => !/^(none|normal)$/.test(getComputedStyle(element, pseudo).content) && hasGround(element, pseudo));
  };
  const showsNothing = stage => isShown(stage) && !textIn(stage).length && !partsIn(stage).some(element => isShown(element) && !element.closest('.piu-hide') && (textIn(element).length || isDrawn(element)));

  const room = element => {
    const box = (element.closest('label') ?? element).getBoundingClientRect(), after = getComputedStyle(element, '::after');
    const grown = after.content !== 'none' && after.position === 'absolute' ? [parseFloat(after.width) || 0, parseFloat(after.height) || 0] : [0, 0];
    return [Math.max(box.width, grown[0]), Math.max(box.height, grown[1])];
  };
  const inTheWholePage = () => {
    const found = [], ids = new Set();
    for (const picture of all('img')) if (picture.complete && !picture.naturalWidth) found.push(`a picture is missing: ${name(picture)}`);
    for (const element of all('[id]')) {
      if (ids.has(element.id)) found.push(`its id “${element.id}” is on something else too: ${name(element)}`);
      ids.add(element.id);
    }
    return found;
  };
  const drawn = phone => {
    const found = all(STAGE).filter(showsNothing).map(stage => `an example shows nothing: ${name(stage)}`);
    for (const element of new Set(all(`${STAGE}, ${OPEN}`).flatMap(partsIn))) {
      if (!isShown(element)) continue;
      const style = getComputedStyle(element), size = parseFloat(style.fontSize);
      if (size < LETTER && !element.closest('svg') && textIn(element).length) found.push(`its words are ${size} pixels high, and 11 is the least: ${name(element)}`);
      if (!phone || !element.matches(PRESSED) || element.tabIndex < 0 || element.closest('[inert]') || style.display === 'inline' || element.matches('[tabindex]:not(a, button, input, select, textarea, summary)')) continue;
      const [across, down] = room(element);
      if (across < FINGER || down < FINGER) found.push(`a finger has only ${Math.round(across)} by ${Math.round(down)} pixels: ${name(element)}`);
    }
    return found;
  };

  const hasHand = element => { const { cursor, pointerEvents } = getComputedStyle(element); return cursor === 'pointer' && pointerEvents !== 'none'; };
  const isUnderAHand = remember(hasHand);
  const isStop = element => element.tabIndex >= 0 && shown(element) && !off(element) && !element.closest('[inert]');
  const holdsAWayIn = element => all('*', element).some(part => part.matches(CONTROL) || part.tabIndex >= 0 || part.control);
  const outOfReach = () => partsIn(document.body).filter(element => isUnderAHand(element) && !isUnderAHand(element.parentElement) && isShown(element) && !element.matches(PRESSED)
    && !element.closest(`${CONTROL}, [inert], [aria-hidden=true]`) && !element.closest('label')?.control && !holdsAWayIn(element)).map(element => `can be pressed, and the keyboard never gets to it: ${name(element)}`);

  const parts = new Map(), stop = document.createElement('button');
  let who, from, entry, missed;
  const kindOf = element => [element.localName, element.type, element.classList[0], element.getAttribute('role')].filter(Boolean).join(' ');
  const kindIn = element => `${kindOf(element)} in ${kindOf(element.parentElement)}`;
  const partsToReach = links => {
    const box = openBox(), inMenu = box?.matches('[role=menu]');
    const able = all(PRESSED, box ?? document.body).filter(element => shown(element) && !off(element) && !element.closest('[inert]'));
    for (const element of able.filter(isStop)) {
      if ((!box && !element.closest(`${STAGE}, :popover-open`)) || (element.type === 'radio' && !element.checked) || (element.localName === 'a' && !links && !inMenu)) continue;
      const kind = `Tab ${kindOf(element)}`;
      if (inMenu || !parts.has(kind)) parts.set(kind, element);
    }
    const byArrows = able.filter(element => element.tabIndex < 0 && (element.matches(CONTROL) || hasHand(element)) && !element.closest('[aria-hidden=true]') && !holdsAWayIn(element));
    const mayTakeOthersAway = element => element.matches('button[type=button]');
    for (const element of [...byArrows.filter(each => !mayTakeOthersAway(each)), ...byArrows.filter(mayTakeOthersAway)]) parts.set(`arrows ${kindIn(element)}`, element);
    return [...parts.keys()];
  };
  const typesIntoItsField = async around => {
    const field = around.querySelector('input:not([type=radio], [type=checkbox]), textarea');
    if (!field || !who.matches('button[type=button]')) return false;
    const was = field.value;
    who.click();
    for (let i = 0; i < 10 && field.value === was; i++) await frames(1);
    return field.value !== was;
  };
  const held = () => document.getElementById(document.activeElement.getAttribute('aria-activedescendant')) ?? document.activeElement;
  const standBefore = async part => {
    who = parts.get(part);
    from = entry = null;
    if (!shown(who)) return [];
    const menu = who.closest('[role=menu]:popover-open');
    missed = menu || who.tabIndex < 0 ? 'the Tab key skips it, and no arrow key gets to it' : 'the Tab key goes past it';
    if (menu) {
      const items = all('[role^=menuitem]', menu), at = items.indexOf(who), before = at && items.at(at - 1);
      (before || who).focus({ preventScroll: true });
      return document.activeElement === who ? [] : ['ArrowDown', 'Tab'];
    }
    if (who.tabIndex < 0) {
      who.scrollIntoView({ block: 'center', behavior: 'instant' });
      await frames(3);
    }
    if (who.tabIndex >= 0) {
      for (let at = who.matches('summary') ? who.parentElement : who; document.activeElement !== stop && at !== document.body; at = at.parentElement) {
        at.before(stop);
        stop.focus({ preventScroll: true });
      }
      return ['Tab'];
    }
    let around = who, stops = [];
    while (!stops.length && around !== document.body) stops = all(PRESSED, around = around.parentElement).filter(isStop);
    if (await typesIntoItsField(around)) return [];
    const field = all('[role=combobox]').find(box => document.getElementById(box.getAttribute('aria-controls'))?.contains(who));
    entry = field ?? stops.find(other => kindIn(other) === kindIn(who)) ?? stops[0];
    entry?.focus();
    from = held();
    return ['ArrowRight', 'ArrowLeft', 'ArrowDown', 'ArrowUp'];
  };
  const passedBy = async () => {
    const there = () => [document.activeElement, held()].includes(who) || (from && held() !== from && kindIn(held()) === kindIn(who));
    for (let i = 0; i < 5 && !there(); i++) await frames(1);
    stop.remove();
    if (there()) return [];
    entry?.focus();
    return [`${missed}: ${name(who)}`];
  };

  const spoken = element => {
    const words = [element.getAttribute('aria-label'), element.title, element.alt, element.placeholder, ...(element.getAttribute('aria-labelledby') ?? '').split(/\s+/).map(id => document.getElementById(id)?.textContent)];
    for (const part of [...element.labels ?? [], ...element.matches('input, select, textarea') ? [] : [element]]) {
      const walk = document.createTreeWalker(part, NodeFilter.SHOW_ALL, node => node === element || (node.nodeType === 1 && (node.matches('[aria-hidden=true]') || !(node.localName === 'title' || shown(node)))) ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT);
      while (walk.nextNode()) words.push(walk.currentNode.nodeType === 3 ? walk.currentNode.data : walk.currentNode.getAttribute?.('aria-label') ?? walk.currentNode.getAttribute?.('alt'));
    }
    return words.some(each => each?.trim());
  };
  const nameless = () => all(PRESSED).filter(element => isShown(element) && !element.closest('[aria-hidden=true]') && (element.tabIndex >= 0 || element.matches(CONTROL)) && !spoken(element)).map(element => `a screen reader has no name for it: ${name(element)}`);

  const unanswered = () => all('[data-ask]').filter(by => isShown(by) && !off(by) && !by.closest('.live, [inert]')).map(by => `asks something, and nobody is there for the answer: ${name(by)}`);

  const accessible = async () => {
    const { violations } = await axe.run(document, {
      elementRef: true, preload: false, resultTypes: ['violations'], runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'],
      rules: Object.fromEntries(['color-contrast', 'link-in-text-block', 'avoid-inline-spacing'].map(rule => [rule, { enabled: false }]))
    });
    return violations.flatMap(({ help, nodes }) => nodes.map(node => `${help}: ${name(node.element)}`));
  };

  const plain = async ({ phone, narrowed }) => {
    const found = inTheWholePage();
    setAsideOtherMixes();
    laidOut();
    found.push(...drawn(phone), ...outOfReach(), ...nameless(), ...unanswered());
    const looked = Math.min(document.querySelector('.page-body').childElementCount, all(PRESSED).filter(isShown).length);
    found.push(...await widths(narrowed));
    return { found, looked };
  };

  return { all, openBox, frames, scrolls, isGone, setAsideOtherMixes, cut, shown, off, put, linesOf, name, notUpYet, ready, plain, partsToReach, standBefore, passedBy, accessible };
})();
