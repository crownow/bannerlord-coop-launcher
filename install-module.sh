#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
SOURCE_MODULE_DIR="$SCRIPT_DIR/module/PersistentWorldMVP"
CROSSOVER_BOTTLES_DIR="${CROSSOVER_BOTTLES_DIR:-$HOME/Library/Application Support/CrossOver/Bottles}"

detect_game_dir() {
  if [[ -n "${TARGET_GAME_DIR:-}" ]]; then
    printf '%s\n' "${TARGET_GAME_DIR}"
    return 0
  fi

  if [[ -n "${BOTTLE_NAME:-}" ]]; then
    printf '%s\n' "$CROSSOVER_BOTTLES_DIR/$BOTTLE_NAME/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord"
    return 0
  fi

  while IFS= read -r path; do
    printf '%s\n' "$path"
    return 0
  done < <(find "$CROSSOVER_BOTTLES_DIR" -path '*/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord' -type d 2>/dev/null | sort)

  return 1
}

GAME_DIR="$(detect_game_dir || true)"
if [[ -z "$GAME_DIR" ]]; then
  echo "Could not find a Bannerlord installation." >&2
  echo "Set TARGET_GAME_DIR or BOTTLE_NAME and try again." >&2
  exit 1
fi

TARGET_MODULE_DIR="${GAME_DIR}/Modules/PersistentWorldMVP"

rm -rf "$TARGET_MODULE_DIR"
mkdir -p "$(dirname "$TARGET_MODULE_DIR")"
cp -R "$SOURCE_MODULE_DIR" "$TARGET_MODULE_DIR"

echo "Installed module to:"
echo "$TARGET_MODULE_DIR"
