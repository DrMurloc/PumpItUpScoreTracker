Object.assign(window.look, (() => {
  const { all, openBox, scrolls, isGone, off, put, linesOf, name } = window.look;
  const NOTHING = [0, 0, 0, 0], BLACK = [0, 0, 0, 1], ENOUGH = 4.5, VEIL = .3, OF_A_KIND = 6;

  const pen = Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d', { willReadFrequently: true });
  const inks = new Map();
  const ink = color => {
    if (!inks.has(color)) {
      pen.clearRect(0, 0, 1, 1);
      pen.fillStyle = color;
      pen.fillRect(0, 0, 1, 1);
      const [r, g, b, a] = pen.getImageData(0, 0, 1, 1).data;
      inks.set(color, [r, g, b, a / 255]);
    }
    return inks.get(color);
  };
  const colorsIn = image => (image.match(/(?:rgba?|color|oklab|oklch|lab|lch|hsla?|hwb)\([^()]*\)|transparent/g) ?? []).map(ink);
  const over = ([r, g, b, a], [R, G, B, A]) => {
    const both = a + A * (1 - a), mix = (top, under) => (top * a + under * A * (1 - a)) / both;
    return both ? [mix(r, R), mix(g, G), mix(b, B), both] : NOTHING;
  };
  const light = color => {
    const [r, g, b] = color.slice(0, 3).map(v => v / 255 <= .04045 ? v / 255 / 12.92 : ((v / 255 + .055) / 1.055) ** 2.4);
    return .2126 * r + .7152 * g + .0722 * b;
  };
  const contrast = (one, two) => {
    const [dark, bright] = [light(one), light(two)].sort((a, b) => a - b);
    return (bright + .05) / (dark + .05);
  };

  const fades = new Map();
  const fadesOf = element => {
    if (!element) return [];
    if (!fades.has(element)) {
      const opacity = +getComputedStyle(element).opacity, outside = fadesOf(element.parentElement);
      fades.set(element, opacity < 1 ? [...outside, { opacity }] : outside);
    }
    return fades.get(element);
  };

  const extras = new Map();
  const extrasOf = element => {
    if (extras.has(element)) return extras.get(element);
    const found = ['::before', '::after'].flatMap(pseudo => {
      const style = getComputedStyle(element, pseudo);
      if (style.content === 'none' || style.content === 'normal' || style.position !== 'absolute') return [];
      let around = element;
      while (around.parentElement && getComputedStyle(around).position === 'static') around = around.parentElement;
      const [left, top, width, height] = [style.left, style.top, style.width, style.height].map(parseFloat);
      return [{ element, pseudo, around, left, top, width, height, moves: style.translate !== 'none' || style.transform !== 'none' }];
    });
    extras.set(element, found);
    return found;
  };
  const covers = ({ around, left, top, width, height }, x, y) => {
    const box = around.getBoundingClientRect(), across = x - box.left - around.clientLeft - left, down = y - box.top - around.clientTop - top;
    return across >= 0 && across <= width && down >= 0 && down <= height;
  };

  const marks = new Map();
  const marksOf = element => {
    if (!marks.has(element)) marks.set(element, [element.localName, ...element.getAttributeNames().filter(name => !/^(id|href|src|alt|title|aria-label)$/.test(name)).map(name => {
      const value = element.getAttribute(name);
      return /^(class|style)$/.test(name) || /^[a-z-]*\d?$/.test(value) ? `${name}=${value}` : name;
    })].join(' '));
    return marks.get(element);
  };
  const kindOf = element => {
    const kind = [];
    for (let up = element; up && kind.length < 5; up = up.parentElement) kind.push(marksOf(up));
    return kind.join(' < ');
  };

  const frames = new Map([[document.body, []]]);
  const framesOf = element => {
    if (!frames.has(element)) frames.set(element, [...getComputedStyle(element).overflow === 'visible' ? [] : [element], ...element.matches(':modal, :popover-open') ? [] : framesOf(element.parentElement)]);
    return frames.get(element);
  };
  const cutBy = (element, [x, y]) => framesOf(element).find(frame => {
    const box = frame.getBoundingClientRect();
    return x < box.left || x > box.right || y < box.top || y > box.bottom;
  });

  const middleOf = ({ element, text }) => {
    if (!text) {
      const box = element.getBoundingClientRect();
      return [box.left + 12, box.top + box.height / 2];
    }
    const [line] = linesOf(text);
    return line && [line.left + line.width / 2, line.top + line.height / 2];
  };
  const written = root => {
    const found = new Map(), many = new Map();
    const walk = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, node => node.nodeType === 3 ? NodeFilter.FILTER_ACCEPT : isGone(node) ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_SKIP);
    const seen = element => element.checkVisibility({ visibilityProperty: true, opacityProperty: true }) && !off(element);
    const add = (kind, words) => {
      const middle = middleOf(words), frame = middle && cutBy(words.element, middle);
      if (!middle || (frame && !scrolls(frame))) return;
      many.set(kind, (many.get(kind) ?? 0) + 1);
      found.set(words.element, { ...words, y: frame ? Infinity : middle[1] + scrollY });
    };
    while (walk.nextNode()) {
      const text = walk.currentNode, element = text.parentElement;
      if (found.has(element) || !/[\p{L}\p{N}?]/u.test(text.data) || element.closest('script, style, template, noscript, select')) continue;
      const kind = kindOf(element);
      if ((many.get(kind) ?? 0) < OF_A_KIND && seen(element)) add(kind, { element, text });
    }
    for (const element of all('input:not([type=hidden], [type=checkbox], [type=radio], [type=range], [type=color], [type=file]), textarea, select', root)) {
      if (element.getBoundingClientRect().width && seen(element) && (element.value || element.placeholder)) add(kindOf(element), { element, pseudo: element.value ? undefined : '::placeholder' });
    }
    return [...found.values()].sort((one, two) => one.y === two.y ? 0 : one.y - two.y);
  };
  const lost = [];
  const isClipped = element => element !== document.body && (getComputedStyle(element).clipPath !== 'none' || isClipped(element.parentElement));
  const standsOn = words => {
    const middle = middleOf(words) ?? [0, 0], [x, y] = middle, stack = document.elementsFromPoint(x, y).reverse().filter((element, i, list) => list.indexOf(element) === i);
    if (!stack.includes(words.element)) {
      if (x >= 0 && x < innerWidth && !isClipped(words.element) && !cutBy(words.element, middle)) lost.push(words.element);
      return [];
    }
    const layers = stack.flatMap(element => [{ element }, ...extrasOf(element).filter(extra => covers(extra, x, y))]).map(layer => ({ ...layer, fades: fadesOf(layer.element) }));
    const own = layers.findLastIndex(layer => layer.element === words.element) + 1;
    return [{ ...words, fades: fadesOf(words.element), under: layers.slice(0, own), above: layers.slice(own) }];
  };
  const onTheirGround = () => {
    const found = [], box = openBox();
    let top = box ? Infinity : null;
    for (const words of written(box ?? document.body)) {
      if (words.y === Infinity) {
        words.element.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
      } else if (top === null || words.y > top + innerHeight - 20) {
        scrollTo({ top: words.y - 140, behavior: 'instant' });
        top = scrollY;
      }
      found.push(...standsOn(words));
    }
    if (!box) scrollTo({ top: 0, behavior: 'instant' });
    return found;
  };

  const paints = new Map();
  const paintsOf = ({ element, pseudo, moves }) => {
    const known = paints.get(element) ?? paints.set(element, {}).get(element), part = pseudo ?? 'own';
    if (known[part]) return known[part];
    const style = getComputedStyle(element, pseudo), color = ink(element instanceof SVGGeometryElement ? style.fill.replace('none', 'transparent') : style.backgroundColor);
    const image = colorsIn(style.backgroundImage), picture = (!pseudo && element.matches('img, canvas, video, image')) || style.backgroundImage.includes('url(');
    if (style.backgroundClip === 'text') return known[part] = [];
    return known[part] = [...color[3] ? [moves ? [color, NOTHING] : [color]] : [], ...image.length ? [[...image, NOTHING]] : [], ...picture ? [null] : []];
  };
  const flat = (layers, depth = 0) => {
    let sum = NOTHING;
    for (let i = 0; i < layers.length;) {
      const fade = layers[i].fades[depth];
      if (!fade) {
        sum = over(layers[i++].paint, sum);
        continue;
      }
      let to = i;
      while (to < layers.length && layers[to].fades[depth] === fade) to++;
      const [r, g, b, a] = flat(layers.slice(i, to), depth + 1);
      sum = over([r, g, b, a * fade.opacity], sum);
      i = to;
    }
    return sum;
  };
  const contrastOf = words => {
    const painted = layers => layers.flatMap(layer => paintsOf(layer).map(choices => ({ choices, fades: layer.fades })));
    const under = painted(words.under), above = painted(words.above), ground = Math.max(0, under.findLastIndex(({ choices, fades }) => choices?.length === 1 && choices[0][3] === 1 && !fades.length));
    const near = under.slice(ground), many = Math.max(1, ...[...near, ...above].map(({ choices }) => choices?.length ?? 0));
    if ([...near, ...above].some(({ choices }) => !choices)) return null;
    const style = getComputedStyle(words.element, words.pseudo), colors = style.backgroundClip === 'text' ? colorsIn(style.backgroundImage) : [ink(words.element instanceof SVGElement ? style.fill : style.webkitTextFillColor)];
    let best = null;
    for (const paint of colors.filter(color => color[3])) for (let i = 0; i < many; i++) {
      const pick = ({ choices, fades }) => ({ paint: choices[Math.min(i, choices.length - 1)], fades }), top = above.map(pick), below = [{ paint: BLACK, fades: [] }, ...near.map(pick)];
      if (flat(top)[3] < VEIL) best = Math.max(best, contrast(flat([...below, ...top]), flat([...below, { paint, fades: words.fades }, ...top])));
    }
    return best;
  };

  const readable = mixes => {
    const page = document.documentElement, was = page.dataset.mix, inert = all('[inert]'), low = new Map(), looked = new Set();
    const still = put('*, *::before, *::after { pointer-events: auto !important } body { background-image: none !important }');
    inert.forEach(element => element.removeAttribute('inert'));
    const words = onTheirGround();
    for (const mix of mixes) {
      page.dataset.mix = mix;
      paints.clear();
      for (const each of words) {
        const has = contrastOf(each);
        if (has === null) continue;
        looked.add(each);
        if (has < ENOUGH) low.set(each, [...low.get(each) ?? [], `${(Math.floor(has * 100) / 100).toFixed(2)} in ${mix}`]);
      }
    }
    page.dataset.mix = was;
    inert.forEach(element => element.setAttribute('inert', ''));
    still.remove();
    return { looked: looked.size, found: [...lost.map(element => `nobody can tell what its words stand on: ${name(element)}`), ...[...low].map(([{ element }, has]) => `its words have a contrast of ${has.join(' and ')}, and need ${ENOUGH}: ${name(element)}`)] };
  };

  return { readable };
})());
