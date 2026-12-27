#!/usr/bin/env bash
# A picture of every example on a page of the mock, as it will ship, at 1280 and 390 pixels, into pictures/ in the epic's folder.
# bash tools/ComponentLibrary/pictures.sh <page> [phoenix2|rise|rise-arcade|phoenix|xx]. The mock has to be at http://localhost:8123.
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec bash "$here/node.sh" "$here/pictures.js" "$@"
