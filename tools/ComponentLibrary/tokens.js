/* Every token the mock names, against the storybook's, in all five mixes.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/tokens.js <storybook address> */
const { chromium } = require('playwright');
(async () => {
  const browser = await chromium.launch(), mock = await browser.newPage(), mine = await browser.newPage(); await mock.goto('http://localhost:8123/#button'); await mine.goto(`${process.argv[2]}/Components/Button`); await mock.waitForTimeout(800);
  const names = await mock.evaluate(() => { const all = new Set(); const walk = rules => { for (const r of rules) { if (r.style) for (const p of r.style) if (p.startsWith('--') && (r.selectorText === ':root' || /^\[data-mix|^:root/.test(r.selectorText || ''))) all.add(p); if (r.cssRules) walk(r.cssRules); } }; for (const s of document.styleSheets) if (/\/lib\//.test(s.href || '')) walk(s.cssRules); return [...all]; });
  let bad = 0;
  for (const mix of ['phoenix2', 'phoenix', 'xx', 'rise', 'rise-arcade']) {
    const read = ([m, all]) => { document.documentElement.dataset.mix = m; const c = getComputedStyle(document.documentElement), d = document.createElement('i'); document.body.append(d); const out = {}; for (const n of all) { const raw = c.getPropertyValue(n).trim(); d.style.color = ''; d.style.color = raw; out[n] = d.style.color ? getComputedStyle(d).color : raw.replace(/\s+/g, ' '); } d.remove(); return out; };
    const a = await mock.evaluate(read, [mix, names]), b = await mine.evaluate(read, [mix, names]);
    for (const n of names) if (a[n].replace(/\s/g, '') !== (b[n] || '').replace(/\s/g, '')) { bad++; console.log(`${mix} ${n}: ${a[n].slice(0, 90)} => ${(b[n] || '(none)').slice(0, 90)}`); }
  }
  console.log(`${names.length} tokens, ${bad} differ`); await browser.close();
})();
