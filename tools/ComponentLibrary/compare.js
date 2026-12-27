/* A page of the storybook beside the same page of the mock, as it will ship.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/compare.js <storybook address> <Name>=<mock page>[,<Name>=<page>…] [--mix phoenix2,xx] [--width 1280,390] [--engine chromium,webkit] [--api] [--out <folder>] [--tree <your worktree>] [--no-pictures]
   It prints what differs, part by part: every piu- element of a section both pages have, by its size, colors, borders and font. And it puts both pages in one picture, the mock on the left.
   --tree serves the stylesheets and scripts from your worktree, so a change shows without a build. */
const fs = require('fs'), path = require('path'), playwright = require('playwright'), where = require('./where');
const args = process.argv.slice(2), opt = (k, d) => { const i = args.indexOf(`--${k}`); return i < 0 ? d : args[i + 1]; }, has = k => args.includes(`--${k}`);
const [base, names] = args, list = s => s.split(',').filter(Boolean), out = opt('out', path.join(where.epic(), 'pictures')), tree = opt('tree'), MOCK = 'http://localhost:8123/';

const serve = async page => { if (tree) await page.route(/\/_content\/ScoreTracker\.(Components|Storybook)\/([\w-]+)\.\w+\.(css|js)$/, r => { const [, lib, name, ext] = /ScoreTracker\.(\w+)\/([\w-]+)\.\w+\.(css|js)$/.exec(r.request().url()); return r.fulfill({ path: path.join(tree, `ScoreTracker/ScoreTracker.${lib}/wwwroot/${name}.${ext}`) }); }); };
const settle = async page => { await page.evaluate(() => document.fonts.ready); await page.waitForTimeout(700); };

/* what one page has: for each section its piu- elements, in order */
const read = () => {
  const KEEP = ['color', 'backgroundColor', 'borderTopWidth', 'borderTopColor', 'borderTopLeftRadius', 'paddingLeft', 'paddingTop', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight', 'letterSpacing', 'textDecorationLine', 'textDecorationColor', 'opacity', 'boxShadow', 'outlineStyle', 'outlineColor', 'gap', 'display'];
  const shown = el => el.checkVisibility() && !el.closest('[data-mock], .nav-new, .gal-pic'), title = s => s.querySelector('h2')?.firstChild?.textContent.trim() || '', parts = {}, words = {};
  /* what a picture would say if it didn't load stands behind it, hidden: it's no word of the part */
  const text = e => [...e.childNodes].map(n => n.nodeType === 3 ? n.data : n.nodeType === 1 && !(n.matches('[data-instead]') && !n.checkVisibility()) ? text(n) : '').join('');
  const body = [...document.querySelectorAll('.page-body')].find(b => b.checkVisibility()); if (!body) return { parts, words, height: document.body.scrollHeight };
  const top = [...body.children].filter(x => !/^(style|template)$/.test(x.localName));
  const add = (name, root) => {
    if (!shown(root)) return;
    (words[name] ??= []).push(...[...root.querySelectorAll('p, td, th, figcaption, dt, dd, li, h3, code')].filter(e => shown(e) && !e.closest('.ex-stage, .duo-stage, .code, .live')).map(e => e.textContent.replace(/\s+/g, ' ').trim()));
    (parts[name] ??= []).push(...[...root.querySelectorAll('[class*="piu-"]')].filter(e => shown(e) && !e.closest('.piu-hide')).map(e => {
      const c = getComputedStyle(e), r = e.getBoundingClientRect(), s = {}; for (const k of KEEP) s[k] = c[k];
      return { is: `${e.localName}.${e.className.baseVal ?? e.className}`, says: (e.localName === 'svg' ? e.firstElementChild?.getAttribute('d') || '' : e.getAttribute('aria-label') || text(e)).replace(/\s+/g, ' ').trim().slice(0, 40), w: Math.round(r.width * 10) / 10, h: Math.round(r.height * 10) / 10, s };
    }));
  };
  for (const x of top) add(x.localName === 'section' ? title(x) : '(top)', x);
  return { parts, words, height: document.body.scrollHeight, sideways: document.documentElement.scrollWidth - document.documentElement.clientWidth };
};

(async () => {
  fs.mkdirSync(out, { recursive: true }); let total = 0;
  for (const engine of list(opt('engine', 'chromium'))) {
    const browser = await playwright[engine].launch();
    for (const width of list(opt('width', '1280,390')).map(Number)) for (const mix of list(opt('mix', 'phoenix2'))) {
      const size = { viewport: { width, height: 900 } }, mock = await browser.newPage(size), mine = await browser.newPage(size), errors = []; await serve(mine);
      mine.on('pageerror', e => errors.push(e.message)); mine.on('console', m => m.type() === 'error' && errors.push(m.text()));
      await mock.addInitScript(m => { localStorage.setItem('piu-lib-ships', '1'); localStorage.setItem('piu-lib-mix', m); }, mix); await mine.addInitScript(m => { try { localStorage.setItem('piu-storybook-mix', m); } catch { } }, mix);
      for (const pair of list(names)) {
        const [name, slug] = pair.split('='), tag = `${slug}${has('api') ? '-api' : ''} ${mix} ${width} ${engine}`; errors.length = 0;
        await mock.goto('about:blank'); await mock.goto(`${MOCK}#${slug}${has('api') ? '-api' : ''}`); await mock.waitForSelector('.page-body > :not(style, template)'); await settle(mock);
        await mine.goto('about:blank'); await mine.goto(`${base}/Components${name === 'Overview' ? '' : `/${name}`}${has('api') ? '#api' : ''}`); await mine.waitForFunction(() => !document.querySelector('.live[aria-busy]'), null, { timeout: 15000 }).catch(() => errors.push('a live example never came up')); await settle(mine);
        const a = await mock.evaluate(read), b = await mine.evaluate(read), said = [];
        for (const t of new Set([...Object.keys(a.parts), ...Object.keys(b.parts)])) {
          const x = a.parts[t], y = b.parts[t]; if (!x || !y) { said.push(`section "${t}" is only in ${x ? 'the mock' : 'the storybook'}`); continue; }
          for (const w of a.words[t]) if (w && !b.words[t].includes(w)) said.push(`${t}: words only in the mock: ${w.slice(0, 150)}`);
          for (const w of b.words[t]) if (w && !a.words[t].includes(w)) said.push(`${t}: words only in the storybook: ${w.slice(0, 150)}`);
          /* pair what is the same part: same element, class and words */
          const left = [...y], key = e => `${e.is}|${e.says.replace(/\s/g, '').slice(0, 30)}`;
          for (const e of x) {
            const i = left.findIndex(o => key(o) === key(e)); if (i < 0) { said.push(`${t}: only in the mock: ${e.is} "${e.says}"`); continue; }
            const o = left.splice(i, 1)[0], d = Object.keys(e.s).filter(k => e.s[k] !== o.s[k]).map(k => `${k} ${e.s[k]} => ${o.s[k]}`); if (Math.abs(e.w - o.w) > .6 || Math.abs(e.h - o.h) > .6) d.unshift(`size ${e.w}x${e.h} => ${o.w}x${o.h}`);
            if (d.length) said.push(`${t}: ${e.is} "${e.says}": ${d.join('; ').slice(0, 330)}`);
          }
          for (const o of left) said.push(`${t}: only in the storybook: ${o.is} "${o.says}"`);
        }
        if (b.sideways > 0) said.push(`the storybook's page is ${b.sideways} px wider than the window`); said.push(...errors.map(e => `error: ${e.slice(0, 200)}`)); total += said.length;
        console.log(`\n== ${tag}: ${Object.values(a.parts).flat().length} parts in the mock, ${Object.values(b.parts).flat().length} in the storybook, ${said.length} differences`); for (const s of said) console.log('   ' + s);
        if (!has('no-pictures')) {
          const shots = []; for (const p of [mock, mine]) shots.push((await p.screenshot({ fullPage: true })).toString('base64'));
          const both = await browser.newPage({ viewport: { width: width * 2 + 24, height: 900 } }); await both.setContent(`<body style="margin:0;display:flex;gap:24px;align-items:flex-start;background:#fff">${shots.map(s => `<img style="width:${width}px" src="data:image/png;base64,${s}">`).join('')}</body>`); await both.waitForTimeout(150);
          await both.screenshot({ path: path.join(out, `${tag.replace(/ /g, '_')}.png`), fullPage: true }); await both.close();
        }
      }
      await mock.close(); await mine.close();
    }
    await browser.close();
  }
  console.log(`\n${total} differences in all. Pictures: ${out}`);
})();
