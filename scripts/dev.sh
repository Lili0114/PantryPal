#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$PANTRYPAL_ROOT"
if [ ! -x "$DOTNET_ROOT/dotnet" ] || [ ! -d frontend/pantrypal-web/node_modules ]; then
  printf 'Run bash scripts/bootstrap.sh first.\n'; exit 1
fi
node scripts/check-ports.mjs
bash scripts/database.sh
dotnet build backend/PantryPal.API --no-restore
dotnet run --no-build --project backend/PantryPal.API --urls http://127.0.0.1:5050 > .local/api.log 2>&1 &
API_PID=$!
cleanup() { kill "$API_PID" 2>/dev/null || true; }
trap cleanup EXIT INT TERM
READY=false
for attempt in $(seq 1 45); do
  if curl --silent --fail http://127.0.0.1:5050/health >/dev/null; then READY=true; break; fi
  if ! kill -0 "$API_PID" 2>/dev/null; then cat .local/api.log; exit 1; fi
  sleep 1
done
if [ "$READY" != true ]; then printf 'The API did not become healthy. Inspect .local/api.log.\n'; exit 1; fi
printf '\nPantryPal: http://127.0.0.1:4200\nAPI: http://127.0.0.1:5050\nStop the app with Ctrl+C. PostgreSQL remains running; use scripts/stop-database.sh to stop it.\n\n'
cd frontend/pantrypal-web
npm start
