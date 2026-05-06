#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")" && pwd)"
DIST="$ROOT/dist"
BUILD="$ROOT/build/pyinstaller"
PYTHON_BIN="${PYTHON_BIN:-/usr/local/bin/python3}"

if [ ! -x "$PYTHON_BIN" ]; then
  PYTHON_BIN="$(command -v python3)"
fi

mkdir -p "$DIST" "$BUILD"

"$PYTHON_BIN" -m PyInstaller \
  --noconfirm \
  --clean \
  --windowed \
  --name "PersistentWorldLauncher" \
  --distpath "$DIST" \
  --workpath "$BUILD" \
  --specpath "$BUILD" \
  --add-data "$ROOT/module/PersistentWorldMVP:payload/module/PersistentWorldMVP" \
  --add-data "$ROOT/server:payload/server" \
  "$ROOT/launcher/app.py"

echo "Standalone launcher built at: $DIST/PersistentWorldLauncher.app using $PYTHON_BIN"
