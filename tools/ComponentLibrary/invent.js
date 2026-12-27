/* The storybook's player is invented, and so are the scores. invented.json says which number stands for which real one, so it's private:
   it lies in the epic's folder and never comes into this repo.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/invent.js <a file or a folder> --check    says whether a real one is in it: a diff, a project
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/invent.js <a folder>                      puts the invented ones in. A second run changes nothing. */
const fs = require('fs'), path = require('path'), where = require('./where');
const [at, check] = process.argv.slice(2), list = JSON.parse(fs.readFileSync(path.join(where.epic(), 'invented.json'), 'utf8'));
const comma = n => Number(n).toLocaleString('en-US'), numbers = new Map(Object.entries(list.numbers));
/* a score, with or without its comma: never part of a color or a path, and never two points of a graph */
const TOKEN = /(?<![\d.#\w])(?<!\d,)(\d{3},\d{3})(?![\d\w]|[.,]\d)|(?<![\d.#\w])(\d{6})(?![\d\w]|[.]\d)/g;
const files = p => fs.statSync(p).isFile() ? [p] : fs.readdirSync(p, { withFileTypes: true }).flatMap(f => /^(art|fonts|bin|obj|\.git|node_modules)$/.test(f.name) ? [] : f.isDirectory() ? files(path.join(p, f.name)) : /\.(js|html|css|json|cs|razor|md|patch|diff|txt|resx)$/.test(f.name) ? [path.join(p, f.name)] : []);

const invent = (text, name) => {
  const held = [], hold = s => { held.push(s); return `\u0001${held.length - 1}\u0002`; };
  /* first what was worked out from a score, where it stands: 2,555 to SSS+ */
  for (const { file, old, now } of list.texts) if (name.endsWith('/' + file) && (file.includes('/') || !name.includes('/pages/'))) { if (!text.includes(old) && !text.includes(now)) console.log(`${name}: not found: ${old}`); text = text.split(old).join(hold(now)); }
  for (const [old, now] of list.names) text = text.replace(new RegExp(old, 'g'), now);
  text = text.replace(TOKEN, m => { const to = numbers.get(m.replace(',', '')); return to === undefined ? m : m.includes(',') ? comma(to) : String(to); });
  return text.replace(/\u0001(\d+)\u0002/g, (_, i) => held[i]);
};

let touched = 0;
for (const file of files(path.resolve(at))) {
  const name = file.replace(/\\/g, '/'), text = fs.readFileSync(file, 'utf8');
  if (check) {
    const left = [...text.matchAll(TOKEN)].map(m => m[0]).filter(m => numbers.has(m.replace(',', ''))).concat(list.names.flatMap(([old]) => text.match(new RegExp(old, 'g')) || []), list.texts.filter(t => name.endsWith('/' + t.file) && (t.file.includes('/') || !name.includes('/pages/')) && text.includes(t.old)).map(t => t.old));
    if (left.length) { touched++; console.log(`${name}: ${[...new Set(left)].slice(0, 12).join(' · ')}`); }
  } else { const now = invent(text, name); if (now !== text) { fs.writeFileSync(file, now); touched++; } }
}
console.log(check ? touched ? `${touched} files still have something old in them` : 'Nothing old in it.' : `${touched} files changed`);
