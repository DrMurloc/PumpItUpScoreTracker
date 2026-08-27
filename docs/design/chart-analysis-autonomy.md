# Chart analysis autonomy — running the annotation pipeline ourselves

**Status (2026-08-26).** Done and validated. The site is now self-sufficient for chart analysis: we
run the annotation pipeline ourselves and produce the snapshot the existing `/Admin/PiuCenter`
import already understands, rather than waiting on piucenter.com to ship a data release. **Phoenix 2 chart analysis exists only because of
this** — piucenter never processed Phoenix 2 and never will.

Supersedes the framing in [tier-lists-overhaul.md](tier-lists-overhaul.md) §8a, which said running
the pipeline ourselves was "explicitly not the plan while piucenter is maintained" and sequenced P2
for "when upstream covers it". Upstream stopped, and handed the pipeline on.

**On the word:** this is a **handoff we accepted**, not a fork of an abandoned project and not a
rival to piucenter. The maintainer published the code and model checkpoints specifically so others
could run it, the site is still up, and we still credit PIU Center throughout. Language in this doc
(and anywhere else this work is described) should stay in that register.

---

## 1. Why

piucenter's maintainer (aesthete) wound the project down:

- **2026-03-02** — closed the community Discord to posting, citing inactivity.
- **2026-05-07** — shipped data release `050726`, announced as *"Phoenix **final** version v2.12.0"*,
  noting *"the automatic annotations have small mistakes for very high level charts like D26+"*.
- Silent since. The site stays up ("no plans to take it down, hosting is free"), so the link-outs and
  the attribution still work — it is frozen, not gone.

The same day, they published the current pipeline as
**[maxwshen/piu-annotate](https://github.com/maxwshen/piu-annotate)** with documentation and model
checkpoints, explicitly inviting this: *"if you have custom simfiles, or simfiles for rise or
phoenix 2, you would be able to use the code to annotate foot use, skills, similar charts, etc — all
the data displayed on piucenter.com."* This is the handoff, in public, on purpose.

> **`piu-annotate` is the repo, not `piu-analysis`.** The older `maxwshen/piu-analysis` is three
> years stale and is *not* what the site ran on. Clone `piu-annotate`.

**Licence: none.** Neither repo carries a LICENSE file; the Discord message grants intent, not a
grant of rights. We run it locally and publish no derived code. A licence line is worth asking for.

### The loop is closed

piu-annotate's one external input is **our own API**. Its README says to get a token at
`piuscores.arroweclip.se/Account` and call `GET /api/charts?count=20000`, saving the result as
`artifacts/accessible-stepcharts/<release>-arroweclipse.json`, "used to filter custom stepcharts from
rayden's simfiles down to those present in Phoenix". The committed file carries **our ChartId GUIDs**
and `piuimages.arroweclip.se` art URLs. piucenter has been consuming PIU Scores as its chart oracle
all along — so the "replace their external input" step is just querying our own catalog, and the
output comes back keyed to charts we already own.

---

## 2. Prerequisites, and why each one is load-bearing

Every item here cost a debugging session. None are optional.

| Requirement | Why |
|---|---|
| **Python 3.12** (not 3.14) | `ruptures` (changepoint segmentation) ships C extensions with wheels only to 3.13. On 3.14 pip source-builds it and dies on missing MSVC. A standalone 3.12 via `uv` matches their own 3.12.2 pin and gets a prebuilt wheel. |
| **`git config core.autocrlf false`** in the piu-annotate clone | The LightGBM checkpoints ship as `.txt`, so Git-for-Windows rewrites every line to CRLF on checkout and **every model fails to load** with thousands of `[LightGBM] [Fatal] Model format error, expect a tree here`. It reads exactly like a corrupt download. Clone with `-c core.autocrlf=false`, or fix and re-checkout. |
| **`PYTHONUTF8=1`** on every invocation | Their `open()` calls assume a UTF-8 default. Windows uses cp1252 and dies partway through the simfile crawl on the first non-ASCII song title. |
| **Directory junction** `C:\home\maxwshen\piu-annotate` to the clone | Dozens of hardcoded `/home/maxwshen/...` output paths. One junction resolves them all; patching them individually is churn against upstream. (Python on Windows reads `/home/...` as drive-relative.) |
| **`model-config.local.yaml`** | Their `model-config.yaml` hardcodes `model.dir` to a Linux path. Copy it with the path rewritten; do not edit theirs. |
| **Empty `__cs_to_manual_json.yaml`** in each chartstruct folder | `predict_limbs` requires the manual-annotation map to exist. `{}` is correct for a run with no hand corrections. |
| **Ignore `environment.yml`** | It is a `conda env export` of their *base* environment — 211 packages including conda itself, with linux-64 build hashes. `conda env create` cannot work on Windows. The real dependency set is ten pip packages: `numpy pandas scipy lightgbm scikit-learn loguru tqdm hackerargs ruptures pyyaml`. (`jsplot` looks like a dependency and is not — it is their own local module.) |

### Three source patches

On a local `piuscores-windows-port` branch in the clone (never pushed — no licence):

1. **`utils.make_basename_url_safe`** — drop `*`. It is URL-safe but illegal in a Windows filename
   (`litmus*`, `P*Light`, `TANO*C`, `* this game does not exist *`). See §4.
2. **`formats/chart.from_stepchart_ssc`** — route metadata through their own `convert_numpy_types`
   before `json.dumps`. Hold-tick counts are numpy `int32` on Windows where they are native ints on
   Linux, and `json.dumps` rejects them.
3. **`display_metadata/similar_charts` + `similar_segments`** — guard zero-variance columns before
   z-scoring. A feature constant across the corpus divides by zero and `NearestNeighbors` rejects the
   NaN. Their corpus had variance everywhere; a newer simfile snapshot does not.

---

## 3. Running it

Step data comes from **[rayden-61/PIU-Simfiles](https://github.com/rayden-61/PIU-Simfiles)** (branch
`stepp1-phoenix`), which piu-annotate is written against and which already carries a
`17 - PHOENIX 2` folder. The Resistance's MediaFire songpacks are the same content from the same
community; rayden's repo is the better source because it is a git pull rather than an AES-encrypted
zip behind a password in a YouTube description.

```bash
# 1. refresh step data
git -C ../PIU-Simfiles pull

# 2. build the charts list from OUR catalog (the authority on what exists)
#    -> api/charts?mix=Phoenix2 with an owner token, or straight from prod-synced local SQL,
#       emitted in the {page,count,totalResults,results[{id,type,shorthand,level,song{...}}]} shape

# 3. seed from the previous release so only new charts pay for limb prediction
cp -r artifacts/chartstructs/<prev>/. artifacts/chartstructs/<new>/

# 4. run all nine stages (~30-45 min seeded; ~3 h cold, limb prediction dominates)
SIMFILES=../PIU-Simfiles/ ./run-pipeline.sh artifacts/accessible-stepcharts/<new>.json <new>

# 5. package for /Admin/PiuCenter
python package_snapshot.py <new> <version_stamp>
```

Scripts live in [tools/ChartAnnotation/](../../tools/ChartAnnotation/). The zip layout is
`version.txt` + `page-content/*.json` + one `<CHART_KEY>.json` per chart at the root — exactly what
`PiuCenterCrawlSaga`'s snapshot path already reads.

### Badges are corpus-relative — always run the whole corpus

Rare-skill thresholds are `np.percentile` over the **whole-corpus** feature store
(`piu_annotate/difficulty/models.py`). Annotating Phoenix 2 alone would compute percentiles over a
few hundred charts and produce badges that mean something different from every existing row. **Run
P1 and P2 together, every time.** Seeding (step 3) makes that cheap rather than slow.

---

## 4. Chart keys: the rules that decide whether an import binds

The chart key *is* the filename *is* the join. `ExternalChartAlias` maps
`(Source, ExternalKey)` to a ChartId; the importer parses the key and matches on
`Normalize(song) | Normalize(artist) | singles|doubles | level | ARCADE|REMIX|SHORTCUT|FULLSONG`.
Everything below is a way that join can silently fail.

### The asterisk trap

`make_basename_url_safe` must drop `*` for Windows to write the file at all — **but the filename is
the key**, so a stripped key no longer matches the seeded piucenter alias:

```
Showdown_-_litmus*_S17_ARCADE   bound      <- the alias we seeded from piucenter
Showdown_-_litmus_S17_ARCADE    UNBOUND    <- what a naive run emits
```

`TryMatch` then parks the twin, because the original alias already owns that ChartId. 57 junk rows
across 12 songs, and no error anywhere.

**`*` is illegal in a Windows *filename* but legal in a *zip entry*.** So the sanitisation is a
local-filesystem concern only: `package_snapshot.py` recomputes each chart's true key from its own
`TITLE`/`ARTIST` metadata and restores `*` on the way into the zip — in the entry names **and**
recursively everywhere a key appears inside `page-content` (`chart-table`'s `name`, the
`stepchart-skills` practice lists, `tierlists`).

### Levels: match the simfile, not the catalog

338 charts were rerated between P1 and P2. piu-annotate matches a catalog entry to a stepchart on
`level == METER`, and rayden's simfiles carry P1-era meters for carried-over songs — so using P2
levels drops all 338 silently. A rerate changes the difficulty label, not the notes, so **emit the
level the simfile has** (P1 level where the chart existed in P1, P2 level for new content). The alias
table already binds those P1-level keys, and new songs auto-match on their P2 level.

### Transliterated artists need an alias — nothing else can fix them

`QUATTUORUX`'s artist is `D-D-Dice Vs. Tanchiky Vs. Karameru` in the simfile (with an **empty**
`#ARTISTTRANSLIT`) and the native Japanese spelling in our catalog. Those are a transliteration of
each other — they share no characters, so normalisation cannot bridge them.

**Do not try to emit the catalog artist into the key.** It was tried and measured: the key charset is
ASCII-only, so a Korean parenthetical like `KiiiKiii (키키)` sanitises to `KiiiKiii_()` and Japanese
vanishes entirely, leaving `Vs._Tanchiky_Vs.` — worse than the romanised value. This is what the
alias table exists for; bind them by hand (`quattuorux-alias-rows.sql`, generated into Downloads, is
the worked example) or resolve them in the admin grid.

### Other known key shapes

- **Localised parentheticals** — we store `IVE (아이브)`, the key carries `IVE`. Hangul survives
  `Normalize`, so the two never meet. Fixed importer-side by stripping a trailing `(...)`.
- **`_v1_` markers** — `make_chartstructs.allowed_multimatch` appends ` v1`/` v2` to `TITLE` for the
  two duplicate-name pairs (Baroque Virus FULL SONG D23, Gargoyle FULL SONG S21). The marker lands
  inside the *song* part of the key. Fixed importer-side by stripping a trailing `_v\d+`.

---

## 5. Fidelity: what we actually verified

Full corpus regenerated and diffed against piucenter's live `050726` on 72 randomly-sampled charts:

| Signal | Result |
|---|---|
| Note counts | 71/72 identical |
| Hold-tick sums | 71/72 identical |
| Segment counts | 68/72 identical |
| eNPS timelines | 70/72 identical |
| Limb prediction | 99.71% mean agreement, exact on 62/72 |
| Per-segment skill badges | 94.8% (exact on 47/68) |

The one deterministic mismatch (`Big_Daddy - USAO D23`: 719/723 arrows, 138/134 holds) has an
**identical total of 857 notes** — four notes reclassified tap-to-hold in rayden's simfile since
piucenter's crawl. An upstream chart correction, not a pipeline defect, and arguably our output is
the more current one. Expect a handful of these against any newer snapshot.

Corpus size parity: 4,413 chartstructs against piucenter's published ~4,414.

---

## 6. Known quality caveat: badges rank by rarity, not prevalence

Inherited from upstream, and worth knowing before trusting a badge as chart identity.
`cli/display_metadata/segment_skills.py` scores each skill by its **percentile against peer charts**,
admits any skill with a nonzero count, and always emits the top 3:

```python
if query_val > 0:                                          # any occurrence qualifies
    percentile = sum(query_val > ref_vals) / len(ref_vals)  # ranked by RARITY
skill_badges = sorted_skills[:3]                           # always three, no floor
```

If 90% of peer charts have zero of a skill, **one** occurrence scores ~0.90 and outranks a skill that
is genuinely everywhere in the chart. Measured: Gothique Resonance S21 has **1** footswitch in 778
rows and Headless Chicken S21 has **40** in 642 — and they carry the same badge.

Two multipliers on top of it:

- **Limb-derived skills are only as real as the ML.** `footswitch` is "repeated identical line where
  the *predicted* limbs differ", so a jack the model reads as alternating feet becomes a footswitch
  that is not in the chart. Upstream already excludes `doublestep` from rare skills for exactly this
  reason — `footswitch`, `hold_footswitch` and `hold_footslide` never got the same guard.
- **Two thresholds sit at the 50th percentile** (`split-2`, `hold footswitch-2`) where the rest are
  96–98. At p50, if over half of peer charts have zero, the threshold *is* zero.

**Consequence for our own chips: rank by absolute prevalence with a minimum density floor, never by
rarity percentile alone.** Rarity answers "unusual for this folder"; identity answers "what this
chart is". Limb-derived skills need a higher floor than geometry-derived ones, because their
false-positive rate is a model artifact rather than a chart property.

### "Sustain time" is the longest run

`chart_table.py` sets `Sustain time = max(range_len(r) for r in roi)` and
`Total time under tension = sum(...)`, where `roi = find_runs(enps_list)` — whose own docstring reads
*"Finds 'runs', or long-ish sections with sustained high eNPS"*. Units are seconds; the threshold is
chart-relative to its own peak density bin. So the metric we already bank as `sustain_time` **is**
longest-run, and labelling it "Longest Run" in the UI is more accurate than "Sustain". Flagging
long-run charts needs no new pipeline work.

---

## 7. Open items

- **Licence** — ask aesthete for a licence line on piu-annotate.
- **Give back** — piucenter.com is still up and still serves static data releases. Offering our P2
  output upstream would keep the ecosystem (and the attribution we already ship) alive.
- **R!SE collaborations are not covered.** The Resistance explicitly excludes them and rayden does not
  carry them, so ~5 songs (Rise Up, Pull me up, Cynical, King's Tomb, Dizzy Dance Street Light) have
  no step data. Co-ops are filtered by the pipeline by design — piucenter never had them either.
- **`Exciting` S3** appears in a P2 key but has no Phoenix 2 chart rows in our catalog. Catalog
  question, not a key question.
