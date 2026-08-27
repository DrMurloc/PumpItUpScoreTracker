#!/usr/bin/env bash
# Runbook for regenerating piucenter-shape annotation data on Windows (Git Bash).
#
# Usage:  ./run-pipeline.sh <charts_list_json> <output_release_name>
#   e.g.  ./run-pipeline.sh artifacts/accessible-stepcharts/050726-arroweclipse.json full050726
#
# Prerequisites handled once (see notes at bottom):
#   - .venv on Python 3.12 (3.14 cannot install ruptures without MSVC)
#   - git core.autocrlf=false in this repo (else the LightGBM .txt models are corrupted)
#   - junction C:\home\maxwshen\piu-annotate -> this repo (satisfies hardcoded Linux paths)
#   - PYTHONUTF8=1 (their code assumes UTF-8 default encoding, Windows uses cp1252)
set -euo pipefail

CHARTS_JSON="${1:-artifacts/accessible-stepcharts/050726-arroweclipse.json}"
RELEASE="${2:-full050726}"
SIMFILES="${SIMFILES:-../PIU-Simfiles/}"        # override: SIMFILES=/path/to/PIU-Simfiles ./run-pipeline.sh ...
CONFIG="artifacts/models/120524/model-config.local.yaml"

PY="./.venv/Scripts/python.exe"
export PYTHONUTF8=1

CS="artifacts/chartstructs/${RELEASE}"
CSL="${CS}/lgbm-120524"

step() { echo; echo "########## $* ##########"; }

mkdir -p "$CS"
[ -f "$CS/__cs_to_manual_json.yaml" ] || echo "{}" > "$CS/__cs_to_manual_json.yaml"

step "1/9 ingest .ssc -> chartstructs"
$PY -m cli.ingest.make_chartstructs \
    --charts_list_json "$CHARTS_JSON" \
    --simfiles_folder "$SIMFILES" \
    --output_chartstruct_folder "$CS/"

step "2/9 limb prediction (singles)"
$PY -m cli.limbuse.predict_limbs --config "$CONFIG" \
    --chart_struct_csv_folder "$CS/" --singles_or_doubles singles

step "3/9 limb prediction (doubles)"
$PY -m cli.limbuse.predict_limbs --config "$CONFIG" \
    --chart_struct_csv_folder "$CS/" --singles_or_doubles doubles

[ -f "$CSL/__cs_to_manual_json.yaml" ] || echo "{}" > "$CSL/__cs_to_manual_json.yaml"

step "4/9 hold-tick metadata"
$PY -m cli.display_metadata.update_chartstruct_holdticks_metadata \
    --chart_struct_csv_folder "$CSL/" --rerun_all True

step "5/9 eNPS timeline"
$PY -m cli.display_metadata.enps_timeline --chart_struct_csv_folder "$CSL/"

step "6/9 segmentation"
$PY -m cli.segment.segment_charts --chart_struct_csv_folder "$CSL/"

# Segment/stepchart feature stores drive the corpus-relative rare-skill
# thresholds, so this must run over the WHOLE corpus -- a subset produces
# different badges than piucenter published.
step "7/9 segment feature stores + difficulty annotation"
$PY -m cli.difficulty.train_segment_difficulty --chart_struct_csv_folder "$CSL/" \
    --rerun_ftstore_segment True --rerun_ftstore_stepchart True
$PY -m cli.difficulty.annotate_segment_difficulty_with_segment_model \
    --chart_struct_csv_folder "$CSL/"

step "8/9 skills, similar charts/segments"
$PY -m cli.page_content.skills_page --chart_struct_csv_folder "$CSL/" --rerun True
$PY -m cli.display_metadata.similar_charts --chart_struct_csv_folder "$CSL/"
$PY -m cli.display_metadata.similar_segments --chart_struct_csv_folder "$CSL/"
$PY -m cli.display_metadata.segment_skills --chart_struct_csv_folder "$CSL/"

step "9/9 page content + chart jsons"
$PY -m cli.page_content.tierlists --chart_struct_csv_folder "$CSL/"
$PY -m cli.page_content.chart_table --chart_struct_csv_folder "$CSL/"
$PY -m cli.chartjson.convert_chartstructs_to_json --chart_struct_csv_folder "$CSL/"
$PY -m cli.chartjson.make_search_json --chart_json_folder "$CSL/chart-json/"

echo
echo "DONE. chart-json:   $CSL/chart-json/"
echo "      page-content: $CSL/page-content/"
echo "      (a snapshot zip for /Admin/PiuCenter = those two folders + version.txt)"
