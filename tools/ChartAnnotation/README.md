# ChartAnnotation

Generates the chart-analysis snapshot that `/Admin/PiuCenter` imports — the per-chart step
analysis (foot use, skill badges, eNPS, segments, hold ticks) that used to come from
[piucenter.com](https://www.piucenter.com). Design and decision log:
[docs/design/chart-analysis-autonomy.md](../../docs/design/chart-analysis-autonomy.md).

**Deliberately not part of `ScoreTracker.sln`** — operator tooling, not product code, and it is
Python besides. The data it produces never enters the repo: the snapshot zip lands in Downloads and
is uploaded by hand at `/Admin/PiuCenter`.

These two scripts are ours. The pipeline they drive is aesthete's, run with their blessing —
[maxwshen/piu-annotate](https://github.com/maxwshen/piu-annotate), cloned separately — see the
design doc for the three source patches it needs to run on Windows, which live on a local
`piuscores-windows-port` branch in that clone.

## Usage

```bash
# from the piu-annotate clone, with these scripts copied in (or referenced by path)
SIMFILES=/c/Users/jonec/repos/PIU-Simfiles/ ./run-pipeline.sh <charts_list_json> <release_name>
python package_snapshot.py <release_name> <version_stamp>
```

`run-pipeline.sh` runs all nine stages in order and is idempotent — every stage skips work already
on disk, so a killed run resumes where it stopped, and seeding a new release folder with a previous
run's CSVs means only genuinely new charts get the expensive limb prediction.

`package_snapshot.py` emits the zip in the exact shape `PiuCenterCrawlSaga` parses: `version.txt`,
`page-content/*.json`, and one `<CHART_KEY>.json` per chart at the root. It also **restores `*` into
the chart keys** — see the design doc §"The asterisk trap", this is not cosmetic.

## Prerequisites

Full list, with the reasoning, in the design doc §2. In short: a Python **3.12** venv (3.14 cannot
build `ruptures`), `core.autocrlf=false` in the piu-annotate clone (otherwise the LightGBM
checkpoints are silently corrupted), `PYTHONUTF8=1`, and a directory junction so the pipeline's
hardcoded `/home/maxwshen/piu-annotate` paths resolve.
