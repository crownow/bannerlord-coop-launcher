#!/bin/bash
set -euo pipefail

HOME_DIR="${HOME:-$(cd ~ && pwd)}"
CROSSOVER_BOTTLES_DIR="${CROSSOVER_BOTTLES_DIR:-$HOME_DIR/Library/Application Support/CrossOver/Bottles}"
BOTTLE_NAME="${BOTTLE_NAME:-}"
if [[ -z "$BOTTLE_NAME" ]]; then
  while IFS= read -r bottle_path; do
    BOTTLE_NAME="$(basename "$(dirname "$bottle_path")")"
    break
  done < <(find "$CROSSOVER_BOTTLES_DIR" -path '*/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord' -type d 2>/dev/null | sort)
fi
if [[ -z "$BOTTLE_NAME" ]]; then
  echo "Could not determine a CrossOver bottle for Bannerlord." >&2
  echo "Set BOTTLE_NAME and try again." >&2
  exit 1
fi

BAT_PATH="${BAT_PATH:-$CROSSOVER_BOTTLES_DIR/${BOTTLE_NAME}/drive_c/run_persistent_world.bat}"
GAME_DIR_WIN="${BANNERLORD_GAME_DIR_WIN:-C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord}"

cat > "$BAT_PATH" <<'BAT'
@echo off
cd /d "__GAME_DIR__\bin\Win64_Shipping_Client"
Bannerlord.exe /singleplayer _MODULES_*Native*SandBoxCore*Sandbox*CustomBattle*StoryMode*BirthAndDeath*PersistentWorldMVP*_MODULES_
BAT

python3 - <<PY
from pathlib import Path
path = Path(r"""$BAT_PATH""")
text = path.read_text(encoding="utf-8")
path.write_text(text.replace("__GAME_DIR__", r"""$GAME_DIR_WIN"""), encoding="utf-8")
PY

echo "Wrote:"
echo "$BAT_PATH"
