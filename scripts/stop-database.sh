#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/env.sh"
pg_ctl -D "$PANTRYPAL_ROOT/.local/postgres" stop -m fast
