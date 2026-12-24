window.look = (() => {
  const STAGE = '.ex-stage, .duo-stage, .play-stage, [data-stage]';
  const PRESSED = 'a[href], button, input:not([type=hidden]), select, textarea, summary, [tabindex], [role=button], [role=link], [role=slider], [role=switch]';
  const SHARED = '[role=radiogroup], [role=tablist], [role=listbox], [role=menu], [role=toolbar], [role=grid], [role=tree]';
  const LETTER = 10.9, FINGER = 24;

  const all = (selector, root = document) => [...root.querySelectorAll(selector)];
  const frames = async many => { while (many--) await new Promise(requestAnimationFrame); };
  const cut = (text, most) => text.length > most ? `${text.slice(0, most)}…` : text;
  const shown = element => element.checkVisibility({ visibilityProperty: true });
  const off = element => element.closest(':disabled, [aria-disabled=true], [inert][aria-busy=true]') || element.closest('label')?.control?.disabled;
  const put = css => { const style = document.createElement('style'); style.textContent = css; document.head.append(style); return style; };

  const name = element => {
    const tag = cut(element.cloneNode(false).outerHTML.replace(/\s+/g, ' ').replace(/<\/[\w-]+>$/, ''), 160);
    const words = cut((element.textContent ?? '').replace(/\s+/g, ' ').trim(), 40);
    const under = element.closest('section[id]')?.querySelector('h2')?.firstChild.textContent;
    return tag + (words && ` “${words}”`) + (under ? `, under “${under}”` : '');
  };

  const ready = async patience => {
    put('*, *::before, *::after { transition: none !important; animation: none !important } #examples, #api, .code[hidden] { display: block !important } .code-pane:has(code:empty) { display: none }');
    const until = performance.now() + patience;
    while (document.querySelector('.live[aria-busy]') && performance.now() < until) await frames(1);
    await document.fonts.ready;
    return all('.live[aria-busy]').map(live => `a live example never came up: ${name(live)}`);
  };

  const cutOff = (element, root) => {
    for (let up = element.parentElement; up !== root; up = up.parentElement) if (getComputedStyle(up).overflowX !== 'visible') return true;
    return false;
  };
  const told = new Set();
  const beyond = (root, left, right) => {
    let most = 0, who = null;
    for (const element of all('*', root)) {
      const box = element.getBoundingClientRect(), by = Math.max(box.right - right, left - box.left);
      if (!box.width || by <= most || told.has(element) || !shown(element) || element.closest('svg *, .piu-hide, [popover], [data-bleeds]') || cutOff(element, root)) continue;
      most = by;
      who = element;
    }
    told.add(who);
    return who ? [name(who)] : [];
  };
  const outside = as => [
    ...all(STAGE).flatMap(stage => {
      const { left, right } = stage.getBoundingClientRect();
      return beyond(stage, left - 2, right + 2).map(who => `sticks out of its example${as}: ${who}`);
    }),
    ...beyond(document.body, -Infinity, document.documentElement.clientWidth + 1).map(who => `sticks out of the window${as}: ${who}`)
  ];
  const widths = async narrowed => {
    const found = outside('');
    if (!narrowed) return found;
    const page = document.documentElement, was = page.dataset.view;
    page.dataset.view = 'phone';
    await frames(2);
    found.push(...outside(' when it is as wide as a phone'));
    page.dataset.view = was;
    return found;
  };

  const room = element => {
    const box = (element.closest('label') ?? element).getBoundingClientRect(), after = getComputedStyle(element, '::after');
    const grown = after.content !== 'none' && after.position === 'absolute' ? [parseFloat(after.width) || 0, parseFloat(after.height) || 0] : [0, 0];
    return [Math.max(box.width, grown[0]), Math.max(box.height, grown[1])];
  };
  const drawn = phone => {
    const found = [], ids = new Set();
    for (const picture of all('img')) if (picture.complete && !picture.naturalWidth) found.push(`a picture is missing: ${name(picture)}`);
    for (const element of all('[id]')) {
      if (ids.has(element.id)) found.push(`its id “${element.id}” is on something else too: ${name(element)}`);
      ids.add(element.id);
    }
    for (const element of new Set(all(STAGE).flatMap(stage => all('*', stage)))) {
      if (!shown(element)) continue;
      const style = getComputedStyle(element), size = parseFloat(style.fontSize);
      if (size < LETTER && !element.closest('svg') && [...element.childNodes].some(node => node.nodeType === 3 && node.data.trim())) found.push(`its words are ${size} pixels high, and 11 is the least: ${name(element)}`);
      if (!phone || !element.matches(PRESSED) || element.tabIndex < 0 || element.closest('[inert]') || style.display === 'inline' || element.matches('[tabindex]:not(a, button, input, select, textarea, summary)')) continue;
      const [across, down] = room(element);
      if (across < FINGER || down < FINGER) found.push(`a finger has only ${Math.round(across)} by ${Math.round(down)} pixels: ${name(element)}`);
    }
    return found;
  };

  const reached = () => {
    const found = [];
    for (const element of all('body *')) {
      if (!shown(element) || element.closest('[inert]')) continue;
      const pressed = element.closest(PRESSED) ?? element.closest('label')?.control;
      if (!pressed) {
        const style = getComputedStyle(element);
        if (style.cursor === 'pointer' && style.pointerEvents !== 'none' && getComputedStyle(element.parentElement).cursor !== 'pointer') found.push(`can be pressed, and the keyboard never gets to it: ${name(element)}`);
      } else if (pressed === element && element.tabIndex < 0 && !off(element) && element.matches('a[href], button, input, select, textarea, summary')) {
        const group = element.closest(SHARED);
        if (!group || !all('*', group).some(other => other.tabIndex >= 0)) found.push(`the Tab key skips it: ${name(element)}`);
      }
    }
    return found;
  };

  const kinds = new Map();
  const stop = document.createElement('button');
  const kindsOfPart = links => {
    if (document.querySelector(':modal')) return [];
    for (const element of all(STAGE).flatMap(stage => all(PRESSED, stage))) {
      if (element.tabIndex < 0 || !shown(element) || off(element) || element.closest('[inert]')) continue;
      if ((element.localName === 'a' && !links) || (element.type === 'radio' && !element.checked)) continue;
      const kind = [element.localName, element.type, element.classList[0], element.getAttribute('role')].filter(Boolean).join(' ');
      if (!kinds.has(kind)) kinds.set(kind, element);
    }
    return [...kinds.keys()];
  };
  const standBefore = kind => {
    for (let at = kinds.get(kind); document.activeElement !== stop && at !== document.body; at = at.parentElement) {
      at.before(stop);
      stop.focus();
    }
  };
  const tabbedTo = kind => {
    const there = document.activeElement === kinds.get(kind);
    stop.remove();
    return there ? [] : [`the Tab key goes past it: ${name(kinds.get(kind))}`];
  };

  const spoken = element => {
    const words = [element.getAttribute('aria-label'), element.title, element.alt, element.placeholder, ...[...element.labels ?? []].map(label => label.textContent)];
    for (const id of (element.getAttribute('aria-labelledby') ?? '').split(/\s+/)) words.push(document.getElementById(id)?.textContent);
    if (!element.matches('input, select, textarea')) {
      const walk = document.createTreeWalker(element, NodeFilter.SHOW_ALL, node => node.nodeType === 1 && node.matches('[aria-hidden=true]') ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT);
      while (walk.nextNode()) words.push(walk.currentNode.nodeType === 3 ? walk.currentNode.data : walk.currentNode.getAttribute?.('aria-label') ?? walk.currentNode.getAttribute?.('alt'));
    }
    return words.some(each => each?.trim());
  };
  const nameless = () => all(PRESSED).filter(element => shown(element) && !element.closest('[aria-hidden=true]') && element.tabIndex >= 0 && !spoken(element)).map(element => `a screen reader has no name for it: ${name(element)}`);

  const accessible = async () => {
    const { violations } = await axe.run(document, {
      elementRef: true, preload: false, resultTypes: ['violations'], runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'],
      rules: Object.fromEntries(['color-contrast', 'link-in-text-block', 'avoid-inline-spacing'].map(rule => [rule, { enabled: false }]))
    });
    return violations.flatMap(({ help, nodes }) => nodes.map(node => `${help}: ${name(node.element)}`));
  };

  const plain = async ({ phone, narrowed }) => ({
    found: [...drawn(phone), ...reached(), ...nameless(), ...await widths(narrowed)],
    looked: Math.min(document.querySelector('.page-body').childElementCount, all(PRESSED).filter(shown).length)
  });

  return { all, frames, cut, shown, off, put, name, ready, plain, kindsOfPart, standBefore, tabbedTo, accessible };
})();
