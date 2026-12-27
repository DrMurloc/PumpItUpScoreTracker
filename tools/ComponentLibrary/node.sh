#!/usr/bin/env bash
# Runs a script with the Node that comes with Playwright's package, so nobody has to install one. require('playwright') works in it.
# bash tools/ComponentLibrary/node.sh <script.js> [arguments]
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
package="$(ls -d "${NUGET_PACKAGES:-$HOME/.nuget/packages}"/microsoft.playwright/*/ | sort -V | tail -1).playwright"
case "$(uname -s)-$(uname -m)" in
    Linux-aarch64) node=linux-arm64/node ;;
    Linux-*) node=linux-x64/node ;;
    Darwin-arm64) node=darwin-arm64/node ;;
    Darwin-*) node=darwin-x64/node ;;
    *) node=win32_x64/node.exe ;;
esac
own() { if command -v cygpath > /dev/null; then cygpath -w "$1"; else echo "$1"; fi; }
export PLAYWRIGHT_PACKAGE="$(own "$package/package")" NODE_PATH="$(own "$here/modules")"
script="$(own "$(realpath "$1")")"; shift
exec "$package/node/$node" "$script" "$@"
