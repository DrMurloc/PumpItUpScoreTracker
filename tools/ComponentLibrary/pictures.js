// What pictures.sh runs.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), where = require('./where');
(async () => {
  const [name, mix = 'phoenix2'] = process.argv.slice(2), out = path.join(where.epic(), 'pictures'), at = 'http://localhost:8123/index.html';
  if (!name) { console.log('Say which page: bash tools/ComponentLibrary/pictures.sh chart-card'); return; }
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch(); let made = 0;
  for (const [size, width, height] of [['desk', 1280, 900], ['phone', 390, 844]]) {
    const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: 2, colorScheme: 'dark', hasTouch: size === 'phone' }), page = await context.newPage();
    await page.addInitScript(m => { localStorage.setItem('piu-lib-mix', m); localStorage.setItem('piu-lib-ships', '1'); }, mix);
    await page.goto(`${at}#${name}`); await page.waitForTimeout(1200);
    const shown = page.locator('#main :is(figure.ex, .play, .duo)'), count = await shown.count();
    for (let i = 0; i < count; i++) {
      const one = shown.nth(i); if (!await one.isVisible()) continue;
      await one.scrollIntoViewIfNeeded(); await page.waitForTimeout(120);
      await one.screenshot({ path: path.join(out, `${name}-${String(i + 1).padStart(2, '0')}-${size}-${mix}.png`) }); made++;
    }
    await context.close();
  }
  await browser.close(); console.log(`${made} pictures in ${out}`);
})();
