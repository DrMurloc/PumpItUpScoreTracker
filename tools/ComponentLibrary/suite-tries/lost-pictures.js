/* Why "without any of its pictures nothing moves" compares part by part since the ticket with the charts.
   bash tools/node.sh tools/suite-tries/lost-pictures.js <address of a served storybook>
   It measured twice, wrote every place down with one digit after the point, and compared the two lists.
   1. Chrome lays out in 64ths of a pixel, and in a drawing that's scaled a part lands 1/64 beside its old place: 1276.15 became 1276.1 and the next 1276.2.
   2. Safari answers a container query inside a card that was never on screen as if the card had no width, so the number at its end was "not there" before and there afterwards. It's right in the frame the card appears.
   Now each part is compared with itself, more than a tenth of a pixel counts, and what's off screen is laid out too, so it looks at more than before. The BAD ones have to be named by both. */
const { chromium, webkit } = require('playwright'), base = process.argv[2];
const PAGES = [['ChartList', 390, webkit], ['OwnScore', 390, webkit], ['FolderPicker', 1280, chromium], ['ChartRow', 1280, chromium]];
const BAD = [['a bubble that comes back wider', 'ChartRow', '.piu-bubble[data-instead]{width:3.5rem!important}'], ['a picture that leaves no room', 'ChartRow', '.piu-chartrow>.piu-jacket[data-instead]{display:none!important}'], ['a grade two pixels lower', 'ChartList', '.piu-grade[data-instead]{height:calc(var(--g) + 2px)!important}']];
const run = async (page, width, engine, css, isNew) => {
  const b = await engine.launch(), p = await b.newPage({ viewport: { width, height: 800 } }); await p.goto(`${base}/Components/${page}`); await p.waitForFunction(() => !document.querySelector('.live[aria-busy]'), null, { timeout: 60000 });
  await p.addStyleTag({ content: `*, *::before, *::after { transition: none !important; animation: none !important;${isNew ? ' content-visibility: visible !important' : ''} } ${css}` });
  const said = await p.evaluate(async isNew => {
    const all = [...document.querySelectorAll('main img')], frame = () => new Promise(requestAnimationFrame); all.forEach(i => { i.loading = 'eager'; }); while (!all.every(i => i.complete && i.naturalWidth)) await frame(); await document.fonts.ready; await frame();
    const parts = [...document.querySelectorAll('main *')].filter(e => !e.closest('svg *, img, [data-instead], [data-counts-pictures]')), at = e => { if (!e.checkVisibility()) return null; const { x, y, width, height } = e.getBoundingClientRect(); return [x, y + scrollY, width, height]; };
    const list = () => parts.filter(e => e.checkVisibility()).map(e => `${e.cloneNode(false).outerHTML.slice(0, 90)} ${at(e).map(n => n.toFixed(1))}`), old = list(), was = parts.map(at);
    all.forEach(i => { i.src = 'data:,'; }); while (!all.every(i => 'lost' in i.dataset && !i.naturalWidth)) await frame(); for (let n = 0; n < 3; n++) await frame();
    const now = list(), is = parts.map(at), far = was.map((a, i) => a && is[i] ? Math.max(...a.map((n, k) => Math.abs(n - is[i][k]))) : !a === !is[i] ? 0 : Infinity);
    return isNew ? far.filter(d => d > .1).length : new Set([...old.filter(x => !now.includes(x)), ...now.filter(x => !old.includes(x))]).size;
  }, isNew); await b.close(); return said;
};
(async () => {
  for (const [page, width, engine] of PAGES) console.log(`GOOD ${page} at ${width} in ${engine.name()}: the old way names ${await run(page, width, engine, '', false)}, the new one ${await run(page, width, engine, '', true)}`);
  for (const [name, page, css] of BAD) for (const engine of [chromium, webkit]) console.log(`BAD ${name}, on ${page} in ${engine.name()}: the old way names ${await run(page, 1280, engine, css, false)}, the new one ${await run(page, 1280, engine, css, true)}`);
})();
