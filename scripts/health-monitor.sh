#!/usr/bin/env bash
set -euo pipefail

HEALTH_URL="${1:-${HEALTH_URL:-http://localhost:5000/api/health}}"
LOG_FILE="${2:-${HEALTH_LOG_FILE:-./logs/health-monitor.log}}"
WEBHOOK_URL="${HEALTH_ALERT_WEBHOOK_URL:-}"
TIMEOUT_SECONDS="${TIMEOUT_SECONDS:-10}"

mkdir -p "$(dirname "$LOG_FILE")"
NOW="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"

BODY=""
HTTP_CODE="$(curl -sS -m "$TIMEOUT_SECONDS" -o /tmp/fabriva_health_body.json -w "%{http_code}" "$HEALTH_URL" || echo "000")"
if [ -f /tmp/fabriva_health_body.json ]; then
  BODY="$(cat /tmp/fabriva_health_body.json)"
  rm -f /tmp/fabriva_health_body.json
fi

STATUS="Unreachable"
IS_ALERT=1

if [ "$HTTP_CODE" = "200" ] && echo "$BODY" | grep -q '"status":"Healthy"'; then
  STATUS="Healthy"
  IS_ALERT=0
elif [ "$HTTP_CODE" = "200" ] || [ "$HTTP_CODE" = "503" ]; then
  STATUS="$(echo "$BODY" | sed -n 's/.*"status":"\([^"]*\)".*/\1/p' | head -n1)"
  [ -z "$STATUS" ] && STATUS="Degraded"
fi

ENTRY="$NOW [$STATUS] HTTP=$HTTP_CODE $HEALTH_URL $BODY"
echo "$ENTRY" | tee -a "$LOG_FILE"

if [ "$IS_ALERT" -eq 1 ] && [ -n "$WEBHOOK_URL" ]; then
  ESCAPED="$(printf '%s' "FABRIVA Health Alert: $ENTRY" | sed 's/"/\\"/g')"
  curl -sS -m "$TIMEOUT_SECONDS" -X POST -H "Content-Type: application/json" \
    -d "{\"text\":\"$ESCAPED\",\"content\":\"$ESCAPED\"}" \
    "$WEBHOOK_URL" >/dev/null || echo "$NOW [AlertError] Failed to deliver webhook" >> "$LOG_FILE"
fi

exit "$IS_ALERT"
