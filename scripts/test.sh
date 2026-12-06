#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$PANTRYPAL_ROOT"
bash scripts/database.sh
export PGPASSWORD=local-development-only
if ! psql -h 127.0.0.1 -p 5433 -U pantrypal -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='pantrypal_tests'" | grep -q 1; then
  createdb -h 127.0.0.1 -p 5433 -U pantrypal pantrypal_tests
fi
export PANTRYPAL_TEST_CONNECTION='Host=127.0.0.1;Port=5433;Database=pantrypal_tests;Username=pantrypal;Password=local-development-only'
dotnet test backend/PantryPal.slnx --no-restore
npm --prefix frontend/pantrypal-web test
npm --prefix frontend/pantrypal-web run build
npm --prefix mcp-server test
npm --prefix mcp-server run build
printf '\nAll local checks passed. Browser E2E tests: see README.md.\n'
