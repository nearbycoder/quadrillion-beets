#!/bin/bash
# Builds the strategy guide: page pictures, HTML, and the finished PDF in site/.
set -e
cd "$(dirname "$0")/.."
PY="uv run -q --with numpy --with pillow --with scipy --with fonttools --with brotli --with pikepdf --with segno python"
[ -f build/guide/img/map_world.jpg ] || $PY guide/maps.py
$PY guide/build.py
"${CHROME:-/Applications/Google Chrome.app/Contents/MacOS/Google Chrome}" --headless --disable-gpu --allow-file-access-from-files --user-data-dir="$(mktemp -d)" --no-pdf-header-footer \
  --virtual-time-budget=20000 --print-to-pdf=build/guide/raw.pdf "file://$PWD/build/guide/guide.html" 2>/dev/null
$PY guide/finish.py
