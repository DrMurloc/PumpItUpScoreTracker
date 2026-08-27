"""Package an annotated release into the zip shape /Admin/PiuCenter's snapshot import parses.

    python package_snapshot.py <release_name> <version_stamp> [out_zip]
    e.g. python package_snapshot.py p2-082626 082626

Layout mirrors piucenter's own data release, which PiuCenterCrawlSaga reads:
    version.txt                       decimal release stamp
    page-content/chart-table.json     full chart enumeration ("name" = the chart key)
    page-content/stepchart-skills.json
    page-content/tierlists.json
    <CHART_KEY>.json                  one per chart, at the zip root

'*' RESTORATION: make_basename_url_safe() has '*' removed locally because it is
illegal in Windows filenames -- but the filename IS the chart key, and '*' is
legal in a zip entry. Stripping it would emit a key that no longer matches the
seeded piucenter alias ('Showdown_-_litmus*_S17' vs 'Showdown_-_litmus_S17'),
which parks as a duplicate unbound alias. So the true key is recomputed from the
chart's own TITLE/ARTIST metadata and restored on the way into the zip -- in the
entry names and everywhere a key appears inside page-content.
"""
import json, os, sys, zipfile

OK_WITH_STAR = set('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789$-_.+!*(),')

def true_key(meta):
    """Rebuild StepchartSSC.shortname() with '*' preserved."""
    raw = '_'.join([f'{meta["TITLE"]} - {meta["ARTIST"]}', meta['DESCRIPTION'], meta['SONGTYPE']])
    raw = raw.replace(' ', '_').replace('/', '_')
    return ''.join(c for c in raw if c in OK_WITH_STAR)

def catalog_artist_overrides(charts, cj, upstream_songs, catalog):
    """For songs piucenter never analyzed (i.e. Phoenix 2 content), our catalog is
    the authority on the key. DISABLED -- it cannot work: the key charset is
    ASCII-only, so a catalog artist stored natively ('KiiiKiii (키키)',
    '打打だいず Vs. Tanchiky Vs. からめる') sanitizes to 'KiiiKiii_()' /
    'Vs._Tanchiky_Vs.' and matches even worse than the romanized .ssc value.
    Transliteration mismatches must be resolved import-side (alias row or an
    artist-insensitive fallback), never by rewriting the key."""
    overrides = {}
    for f in charts:
        with open(os.path.join(cj, f), encoding='utf-8') as fh:
            meta = json.load(fh)[2]
        title = meta['TITLE']
        if title in upstream_songs:
            continue
        artist = catalog.get(title)
        if not artist or artist == meta['ARTIST']:
            continue
        overrides[f[:-5]] = true_key({**meta, 'ARTIST': artist})
    return overrides


def rewrite(node, keymap):
    """Recursively swap sanitized keys for true keys anywhere they appear."""
    if isinstance(node, str):
        return keymap.get(node, node)
    if isinstance(node, list):
        return [rewrite(x, keymap) for x in node]
    if isinstance(node, dict):
        return {rewrite(k, keymap): rewrite(v, keymap) for k, v in node.items()}
    return node

rel = sys.argv[1]
ver = sys.argv[2]
out = sys.argv[3] if len(sys.argv) > 3 else rf"C:\Users\jonec\Downloads\piucenter-snapshot-{ver}.zip"
csl = os.path.join('artifacts', 'chartstructs', rel, 'lgbm-120524')
cj, pc = os.path.join(csl, 'chart-json'), os.path.join(csl, 'page-content')
if not os.path.isdir(cj):
    sys.exit(f'no chart-json in {csl}')

charts = [f for f in sorted(os.listdir(cj)) if f.endswith('.json') and not f.startswith('__')]
upstream_songs, catalog = set(), {}
up = os.path.join('artifacts', 'accessible-stepcharts', '050726-arroweclipse.json')
if os.path.isfile(up):
    with open(up, encoding='utf-8') as fh:
        upstream_songs = {c['song']['name'] for c in json.load(fh)['results']}
cat_file = os.environ.get('CATALOG_ARTISTS')
if cat_file and os.path.isfile(cat_file):
    for line in open(cat_file, encoding='utf-8'):
        if '|~|' in line:
            n, a = line.strip().split('|~|', 1)
            if a:
                catalog[n] = a

keymap = {}
for f in charts:
    with open(os.path.join(cj, f), encoding='utf-8') as fh:
        meta = json.load(fh)[2]
    sanitized = f[:-5]
    tk = true_key(meta)
    if tk != sanitized:
        keymap[sanitized] = tk

pages = [f for f in sorted(os.listdir(pc)) if f.endswith('.json')] if os.path.isdir(pc) else []
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    z.writestr('version.txt', ver)
    for f in pages:
        with open(os.path.join(pc, f), encoding='utf-8') as fh:
            data = json.load(fh)
        z.writestr(f'page-content/{f}', json.dumps(rewrite(data, keymap), ensure_ascii=False))
    for f in charts:
        entry = keymap.get(f[:-5], f[:-5]) + '.json'
        z.write(os.path.join(cj, f), entry)

print(f'wrote {out}')
print(f'  version.txt  = {ver}')
print(f'  page-content = {len(pages)} files: {", ".join(pages)}')
print(f'  chart jsons  = {len(charts)}')
print(f"  keys with '*' restored = {len(keymap)}")
for k, v in list(keymap.items())[:6]:
    print(f'      {k}  ->  {v}')
print(f'  size         = {os.path.getsize(out)/1048576:.1f} MB')
