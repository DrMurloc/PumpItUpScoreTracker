/* What keeps its old size when words change in place, as Blazor, a Time's script or a late font change them. In Safari's engine a grid aligned by its baseline does.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/stale.js <storybook address> Name,Name [webkit|chromium] [1280,390]
   It makes every word longer, then shorter, and compares the page with itself laid out afresh. */
const pw = require('playwright'), base = process.argv[2].replace(/\/$/, '');
const pages = process.argv[3].split(','), engines = (process.argv[4] || 'webkit').split(','), widths = (process.argv[5] || '1280,390').split(',').map(Number);
(async () => { for (const engine of engines) { const b = await pw[engine].launch(); for (const width of widths) { const p = await b.newPage({ viewport: { width, height: 900 } });
  for (const name of pages) { await p.goto(`${base}/Components/${name}`); await p.addStyleTag({ content: '*,*::before,*::after{transition:none!important;animation:none!important;content-visibility:visible!important}' }); await p.evaluate(() => document.fonts.ready); await p.waitForFunction(() => !document.querySelector('.live[aria-busy]'), null, { timeout: 20000 }).catch(() => {}); await p.waitForTimeout(200);
    const found = await p.evaluate(async () => {
      const main = document.querySelector('main'), out = [];
      const nodes = () => { const w = document.createTreeWalker(main, NodeFilter.SHOW_TEXT), all = []; while (w.nextNode()) { const n = w.currentNode, at = n.parentElement; if (n.data.trim() && !at.closest('svg,style,script,pre,code,textarea,select') && at.checkVisibility()) all.push(n); } return all; };
      const parts = [...main.querySelectorAll('*')].filter(x => !x.closest('svg *') && x.checkVisibility());
      const sizes = () => parts.map(x => { const r = x.getBoundingClientRect(); return [r.width, r.height]; });
      const frame = () => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      for (const [how, turn] of [['longer', t => `${t} and more`], ['shorter', t => t.trim().slice(0, 2)]]) {
        const all = nodes(), was = all.map(n => n.data); sizes(); await frame();
        all.forEach(n => { n.data = turn(n.data); }); await frame(); const now = sizes();
        main.style.display = 'none'; main.getBoundingClientRect(); main.style.display = ''; await frame(); const afresh = sizes();
        const off = parts.filter((x, i) => Math.abs(now[i][0] - afresh[i][0]) > .6 || Math.abs(now[i][1] - afresh[i][1]) > .6), inner = off.filter(x => !off.some(y => y !== x && x.contains(y)));
        const outer = off.filter(x => !off.some(y => y !== x && y.contains(x)));
        for (const x of outer.slice(0, 5)) { const j = parts.indexOf(x); out.push(`${how}, outermost: <${x.tagName.toLowerCase()} class="${x.className}" style="${x.getAttribute('style') ?? ''}"> under ${x.closest('section')?.id ?? 'the top'} in <${x.parentElement.tagName.toLowerCase()} class="${x.parentElement.className}"> “${x.textContent.trim().slice(0, 40)}” ${now[j].map(v => v.toFixed(1)).join('×')}, afresh ${afresh[j].map(v => v.toFixed(1)).join('×')}`); }
        for (const x of [...new Set(inner.map(x => x.parentElement))].slice(0, 6)) { const i = parts.indexOf(x), k = inner.find(y => y.parentElement === x), j = parts.indexOf(k); out.push(`${how}: <${x.tagName.toLowerCase()} class="${x.className}"> holds <${k.tagName.toLowerCase()} class="${k.className}"> “${k.textContent.trim().slice(0, 30)}” ${now[j].map(v => v.toFixed(1)).join('×')}, afresh ${afresh[j].map(v => v.toFixed(1)).join('×')}`); }
        all.forEach((n, i) => { n.data = was[i]; }); main.style.display = 'none'; main.getBoundingClientRect(); main.style.display = ''; await frame();
      }
      return out;
    });
    console.log(`${engine} ${width} ${name}: ${found.length ? '\n   ' + found.join('\n   ') : 'fine'}`); }
  await p.close(); } await b.close(); } })();
