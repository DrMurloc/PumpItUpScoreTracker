/* Two dumps of the site's pages, before and after a change: which differ, and where. What changes on every request (tokens, ids, the clock) is taken out first.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/same-pages.js <folder before> <folder after> */
const fs = require('fs'), path = require('path'), [before, after] = process.argv.slice(2);
const plain = t => t.replace(/<!--Blazor:\{.*?\}-->/g, m => `<!--Blazor:${(/"type":"(\w+)"/.exec(m) || [])[1]}-->`).replace(/<!--Blazor-Server-Component-State:[^>]*-->/g, '<!--state-->').replace(/(__RequestVerificationToken"[^>]*value=")[^"]*/g, '$1x').replace(/CfDJ8[\w-]+/g, 'x')
  .replace(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/gi, 'id').replace(/\b(mud\w*|popover\w*|dialog\w*)-?[0-9a-f]{8,}/gi, '$1-id').replace(/\d{4}-\d\d-\d\dT[\d:.+Z-]+/g, 'time').replace(/(Request ID:<\/strong> <code>)[\w-]+/g, '$1x').replace(/(Last Updated .*?)\d+\/\d+\/\d+ [\d:]+ [AP]M/g, '$1x').replace(/data-(?:utc|ends|until|at)="[^"]*"/g, 'data-time');
const files = [...new Set([...fs.readdirSync(before), ...fs.readdirSync(after)])].sort(); let same = 0, differ = 0;
for (const f of files) {
  const [a, b] = [before, after].map(d => { try { return plain(fs.readFileSync(path.join(d, f), 'utf8')).split('\n'); } catch { return null; } });
  if (!a || !b) { differ++; console.log(`${f}: only in one`); continue; }
  if (a.join('\n') === b.join('\n')) { same++; continue; }
  differ++; const left = new Set(a), right = new Set(b), gone = a.filter(l => !right.has(l)), come = b.filter(l => !left.has(l)); console.log(`${f}: ${gone.length} lines gone, ${come.length} come, ${a.length} => ${b.length} lines`);
  for (const l of gone.slice(0, 4)) console.log('   - ' + l.trim().slice(0, 190)); for (const l of come.slice(0, 4)) console.log('   + ' + l.trim().slice(0, 190));
}
console.log(`${same} pages the same, ${differ} not`);
