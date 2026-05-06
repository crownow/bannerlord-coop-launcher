#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")" && pwd)"
LAUNCHER_APP="$ROOT/launcher/app.py"
DIST_DIR="$ROOT/dist-windows"
HOME_DIR="${HOME:-$(cd ~ && pwd)}"
BOTTLES_DIR="${CROSSOVER_BOTTLES_DIR:-$HOME_DIR/Library/Application Support/CrossOver/Bottles}"
CROSSOVER_WINE_BIN="${CROSSOVER_WINE_BIN:-/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine}"
WIN_PYTHON="${WIN_PYTHON:-C:\\Python311\\python.exe}"
WIN_PYINSTALLER="${WIN_PYINSTALLER:-C:\\Python311\\Scripts\\pyinstaller.exe}"
WIN_WORK="${WIN_BUILD_WORKDIR:-C:\\pwbuild\\work}"
WIN_SPEC="${WIN_BUILD_SPECDIR:-C:\\pwbuild\\spec}"
WIN_NAME="${WIN_LAUNCHER_NAME:-PersistentWorldLauncherWin}"

detect_bottle_name() {
  if [[ -n "${BOTTLE_NAME:-}" ]]; then
    printf '%s\n' "$BOTTLE_NAME"
    return 0
  fi
  while IFS= read -r python_dir; do
    basename "$(dirname "$(dirname "$python_dir")")"
    return 0
  done < <(find "$BOTTLES_DIR" -path '*/drive_c/Python311' -type d 2>/dev/null | sort)
  return 1
}

BOTTLE_NAME="$(detect_bottle_name || true)"
if [[ -z "$BOTTLE_NAME" ]]; then
  echo "Could not determine a CrossOver bottle with Windows Python 3.11." >&2
  echo "Set BOTTLE_NAME and try again." >&2
  exit 1
fi

mkdir -p "$DIST_DIR"

LAUNCHER_WIN="$(printf '%s' "$LAUNCHER_APP" | sed 's#^/Users#Z:\\Users#; s#/#\\\\#g')"
ROOT_WIN="$(printf '%s' "$ROOT" | sed 's#^/Users#Z:\\Users#; s#/#\\\\#g')"

"$CROSSOVER_WINE_BIN" \
  --bottle "$BOTTLE_NAME" \
  "$WIN_PYINSTALLER" \
  --noconfirm \
  --clean \
  --windowed \
  --onefile \
  --name "$WIN_NAME" \
  --distpath "${ROOT_WIN}\\dist-windows" \
  --workpath "$WIN_WORK" \
  --specpath "$WIN_SPEC" \
  --add-data "${ROOT_WIN}\\module\\PersistentWorldMVP;payload\\module\\PersistentWorldMVP" \
  --add-data "${ROOT_WIN}\\server;payload\\server" \
  "$LAUNCHER_WIN"

echo "Built Windows launcher:"
echo "$DIST_DIR/${WIN_NAME}.exe"
