#!/bin/bash
set -e

if [ $# -lt 2 ]; then
  echo "Usage: $0 <display-name> <server-base-url> [company-name] [lord-name] [clan-name] [culture] [player-role] [output-file]"
  echo "Example: $0 Player2 http://192.168.1.50:8787 CompanyA Andros 'House Andros' empire steward ./player2-config.json"
  exit 1
fi

DISPLAY_NAME="$1"
SERVER_BASE_URL="$2"
COMPANY_NAME="${3:-CompanyA}"
LORD_NAME="${4:-$DISPLAY_NAME}"
CLAN_NAME="${5:-House $DISPLAY_NAME}"
CULTURE="${6:-empire}"
PLAYER_ROLE="${7:-marshal}"
OUTPUT_FILE="${8:-./persistent-world-config.${DISPLAY_NAME}.json}"
PLAYER_KEY="$(python3 - <<'PY'
import uuid
print(uuid.uuid4().hex)
PY
)"

cat > "$OUTPUT_FILE" <<EOF
{
  "serverBaseUrl": "$SERVER_BASE_URL",
  "playerKey": "$PLAYER_KEY",
  "displayName": "$DISPLAY_NAME",
  "lordName": "$LORD_NAME",
  "clanName": "$CLAN_NAME",
  "culture": "$CULTURE",
  "companyName": "$COMPANY_NAME",
  "playerRole": "$PLAYER_ROLE"
}
EOF

echo "Wrote client config to: $OUTPUT_FILE"
