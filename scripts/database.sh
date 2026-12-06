#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$PANTRYPAL_ROOT"
for tool in initdb pg_ctl psql createdb; do
  if ! command -v "$tool" >/dev/null; then printf 'PostgreSQL binaries are required. Install PostgreSQL or use Docker Compose.\n'; exit 1; fi
done
mkdir -p .local/postgres-socket
chmod 700 .local
if [ ! -f .local/postgres/PG_VERSION ]; then
  printf '%s' 'local-development-only' > .local/postgres-password
  chmod 600 .local/postgres-password
  initdb -D "$PANTRYPAL_ROOT/.local/postgres" --username=pantrypal --auth=scram-sha-256 --pwfile="$PANTRYPAL_ROOT/.local/postgres-password" --encoding=UTF8 --locale=C
fi
if ! pg_ctl -D .local/postgres status >/dev/null 2>&1; then
  pg_ctl -D .local/postgres -l .local/postgres.log -o "-p 5433 -h 127.0.0.1 -k \"$PANTRYPAL_ROOT/.local/postgres-socket\"" start
fi
export PGPASSWORD=local-development-only
if ! psql -h 127.0.0.1 -p 5433 -U pantrypal -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='pantrypal'" | grep -q 1; then
  createdb -h 127.0.0.1 -p 5433 -U pantrypal pantrypal
fi
printf 'Project-local PostgreSQL is ready on 127.0.0.1:5433.\n'
