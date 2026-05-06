#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT="$SCRIPT_DIR"
HOME_DIR="${HOME:-$(cd ~ && pwd)}"
DEFAULT_WINE_BIN="/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine"
CSC="${CSC_PATH:-C:\\windows\\Microsoft.NET\\Framework\\v4.0.30319\\csc.exe}"
CROSSOVER_WINE_BIN="${CROSSOVER_WINE_BIN:-$DEFAULT_WINE_BIN}"
GAME_DIR_WIN="${BANNERLORD_GAME_DIR_WIN:-C:\\Program Files (x86)\\Steam\\steamapps\\common\\Mount & Blade II Bannerlord}"
BOTTLES_DIR="${CROSSOVER_BOTTLES_DIR:-$HOME_DIR/Library/Application Support/CrossOver/Bottles}"

detect_bottle_name() {
  if [[ -n "${BOTTLE_NAME:-}" ]]; then
    printf '%s\n' "$BOTTLE_NAME"
    return 0
  fi
  while IFS= read -r bottle_path; do
    basename "$(dirname "$(dirname "$(dirname "$bottle_path")")")"
    return 0
  done < <(find "$BOTTLES_DIR" -path '*/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord' -type d 2>/dev/null | sort)
  return 1
}

BOTTLE="$(detect_bottle_name || true)"
if [[ -z "$BOTTLE" ]]; then
  echo "Could not determine a CrossOver bottle for Bannerlord." >&2
  echo "Set BOTTLE_NAME and try again." >&2
  exit 1
fi

WINDOWS_ROOT=$(printf '%s' "$ROOT" | sed 's#^/Users#Z:\\Users#; s#/#\\\\#g')
OUT="${WINDOWS_ROOT}\\\\module\\\\PersistentWorldMVP\\\\bin\\\\Win64_Shipping_Client\\\\PersistentWorldMVP.dll"
SRC_DIR="$ROOT/module/PersistentWorldMVP/src"

ARGS=(
  /nologo
  /target:library
  /langversion:latest
  "/out:$OUT"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.Library.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.Core.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.Engine.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.DotNet.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.CampaignSystem.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\TaleWorlds.MountAndBlade.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\Newtonsoft.Json.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\mono\\lib\\mono\\4.7.2-api\\System.Net.Http.dll"
  "/r:${GAME_DIR_WIN}\\bin\\Win64_Shipping_Client\\mono\\lib\\mono\\4.7.2-api\\Facades\\netstandard.dll"
)

while IFS= read -r source_file; do
  windows_source=$(printf '%s' "$source_file" | sed 's#^/Users#Z:\\Users#; s#/#\\\\#g')
  ARGS+=("$windows_source")
done < <(find "$SRC_DIR" -name '*.cs' | sort)

"$CROSSOVER_WINE_BIN" \
  --bottle "$BOTTLE" \
  "$CSC" \
  "${ARGS[@]}"

echo "Built module DLL:"
echo "$ROOT/module/PersistentWorldMVP/bin/Win64_Shipping_Client/PersistentWorldMVP.dll"
