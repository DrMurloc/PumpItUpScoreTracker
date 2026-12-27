/* The site's new menu loads the library. Does any part of it look or stand otherwise with your stylesheets and scripts than with the ones before?
   Before: a folder with the old files, one each: git show <base>:ScoreTracker/ScoreTracker.Components/wwwroot/<file> > <folder>/<file>   (in Git Bash with MSYS_NO_PATHCONV=1)
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/same-menu.js <address of a served storybook> <that folder> [chromium,webkit] [1280] [phoenix-2,xx]
   It opens the menu, types a level, a song and a player, opens the mixes, and compares every part's place and look. Under 960 pixels it's the phone's sheet: give 1280,390 for both. */
const pw = require('playwright'), fs = require('fs'), path = require('path'), [base, OLD, engines = 'chromium,webkit', widths = '1280', mixes = 'phoenix-2,xx'] = process.argv.slice(2);
const read = () => {
  const KEEP = ['color', 'backgroundColor', 'borderTopWidth', 'borderTopColor', 'borderTopLeftRadius', 'paddingLeft', 'paddingTop', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight', 'letterSpacing', 'opacity', 'boxShadow', 'outlineStyle', 'gap', 'display', 'position', 'zIndex', 'overflow', 'visibility', 'textShadow', 'backgroundImage', 'transform', 'cursor'];
  return [...document.body.querySelectorAll('*')].filter(e => !e.closest('main, script, style')).map(e => { const r = e.getBoundingClientRect(), c = getComputedStyle(e); return { is: `${e.localName}.${e.className.baseVal ?? e.className}`.slice(0, 80), at: e.checkVisibility() ? [r.x, r.y, r.width, r.height].map(n => +n.toFixed(2)).join(' ') : 'hidden', s: KEEP.map(k => c[k]).join('|') + '|' + getComputedStyle(e, '::before').content + getComputedStyle(e, '::after').content }; });
};
const PEOPLE = JSON.stringify([{ name: 'TWISTR', tag: '#0212', mark: 'rival', picture: 'https://piu.test/face.png', to: '/Player/7' }, { name: 'Luzia', tag: '#0044', mark: 'community', picture: 'https://piu.test/face.png', flag: 'https://piu.test/flag.png', country: 'Brazil', to: '/Player/8' }]);
const boxOf = p => p.locator(p.viewportSize().width < 960 ? '[data-panel=sheet] [data-panel=box] input' : '[data-panel=bar] [data-panel=box] input');
const steps = [
  ['closed', async () => { }],
  ['open', async p => { await p.locator(p.viewportSize().width < 960 ? '[data-panel=open]' : '[data-panel=menu]').click(); }],
  ['a level', async p => { await boxOf(p).fill('s21'); }],
  ['a song', async p => { await boxOf(p).fill('od'); }],
  ['a player', async p => { await boxOf(p).fill('twi'); }],
  ['the mixes', async p => { await p.keyboard.press('Escape'); await p.keyboard.press('Escape'); await p.waitForTimeout(400); await p.locator('[data-panel=mix]:visible').first().click({ timeout: 4000 }); }]
];
(async () => {
  let compared = 0, differ = 0;
  for (const engine of engines.split(',')) for (const width of widths.split(',').map(Number)) for (const mix of mixes.split(',')) {
    const b = await pw[engine].launch(), said = {};
    for (const when of ['before', 'now']) {
      const p = await b.newPage({ viewport: { width, height: 800 } }), errors = []; p.on('pageerror', e => errors.push(e.message)); let swapped = 0;
      await p.route('**/Search/People/**', r => r.fulfill({ contentType: 'application/json', body: PEOPLE })); await p.route('https://piu.test/**', r => r.fulfill({ contentType: 'image/svg+xml', body: '<svg xmlns="http://www.w3.org/2000/svg" width="80" height="80"><rect width="80" height="80" fill="teal"/></svg>' }));
      if (when === 'before') await p.route(/_content\/ScoreTracker\.Components\/[\w-]+(\.\w+)?\.(css|js)$/, r => { const [, name, , ext] = /\/([\w-]+?)(\.\w+)?\.(css|js)$/.exec(r.request().url()), f = path.join(OLD, `${name}.${ext}`); swapped++; return r.fulfill({ contentType: ext === 'css' ? 'text/css' : 'text/javascript', body: fs.existsSync(f) ? fs.readFileSync(f) : '' }); });
      await p.goto(`${base}/TierLists/Single/21?mix=${mix}`); await p.addStyleTag({ content: '*,*::before,*::after{transition:none!important;animation:none!important;caret-color:transparent!important}' }); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(500);
      said[when] = {}; for (const [name, go] of steps) { try { await go(p); } catch (e) { errors.push(`${name}: ${e.message.split('\n')[0]}`); } await p.waitForTimeout(700); said[when][name] = await p.evaluate(read); }
      if (errors.length) console.log(engine, width, mix, when, errors.join(' | ').slice(0, 300)); if (when === 'before' && !swapped) console.log('nothing was swapped'); await p.close();
    }
    for (const [name] of steps) {
      const [a, c] = [said.before[name], said.now[name]]; compared += a.length; const off = a.map((x, i) => [x, c[i]]).filter(([x, y]) => !y || x.is !== y.is || x.at !== y.at || x.s !== y.s); if (a.length !== c.length) console.log(engine, width, mix, name, `${a.length} parts, now ${c.length}`);
      differ += off.length; if (off.length) console.log(engine, width, mix, name, off.length, 'differ, the first:', off[0][0].is, off[0][0].at, '=>', off[0][1]?.at, off[0][0].s === off[0][1]?.s ? '' : off[0][0].s.split('|').map((v, i) => [v, off[0][1]?.s.split('|')[i]]).filter(([v, w]) => v !== w).slice(0, 4).join(' ; '));
    }
    console.log(engine, width, mix, 'in sight:', steps.map(([name]) => `${name} ${said.now[name].filter(x => x.at !== 'hidden').length}`).join(', ')); await b.close();
  }
  console.log(`${compared} parts compared, ${differ} differ`);
})();
