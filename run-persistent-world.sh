#!/bin/bash
set -euo pipefail

HOME_DIR="${HOME:-$(cd ~ && pwd)}"
CROSSOVER_BOTTLES_DIR="${CROSSOVER_BOTTLES_DIR:-$HOME_DIR/Library/Application Support/CrossOver/Bottles}"
BAT_EXE="${BAT_EXE:-C:\run_persistent_world.bat}"
CROSSOVER_WINE_BIN="${CROSSOVER_WINE_BIN:-/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine}"

detect_bottle_name() {
  if [[ -n "${BOTTLE_NAME:-}" ]]; then
    printf '%s\n' "$BOTTLE_NAME"
    return 0
  fi
  while IFS= read -r bottle_path; do
    basename "$(dirname "$(dirname "$(dirname "$bottle_path")")")"
    return 0
  done < <(find "$CROSSOVER_BOTTLES_DIR" -path '*/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord' -type d 2>/dev/null | sort)
  return 1
}

BOTTLE="$(detect_bottle_name || true)"
if [[ -z "$BOTTLE" ]]; then
  echo "Could not determine a CrossOver bottle for Bannerlord." >&2
  echo "Set BOTTLE_NAME and try again." >&2
  exit 1
fi

"$CROSSOVER_WINE_BIN" \
  --bottle "$BOTTLE" \
  "$BAT_EXE"
