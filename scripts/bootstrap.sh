#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$PANTRYPAL_ROOT"
case "$(uname -s)" in
  Darwin|Linux) ;;
  *) printf 'For Windows, use Docker Desktop and docs/windows-setup.md instead of this script.\n'; exit 1 ;;
esac
if ! command -v node >/dev/null || ! command -v npm >/dev/null; then
  printf 'Install a supported Node.js version and npm before continuing; see README.md.\n'; exit 1
fi
node -e 'const [major, minor, patch] = process.versions.node.split(".").map(Number); if (!(major === 22 && (minor > 22 || minor === 22 && patch >= 3) || major === 24 && minor >= 15 || major >= 26)) { console.error("Use Node.js 22.22.3+ within 22.x, 24.15.0+ within 24.x, or 26+." ); process.exit(1); }'
for tool in curl tar; do
  if ! command -v "$tool" >/dev/null; then printf 'Missing prerequisite: %s\n' "$tool"; exit 1; fi
done
mkdir -p .tools .cache .local
if [ ! -x "$DOTNET_ROOT/dotnet" ]; then
  curl -L --fail --show-error https://dot.net/v1/dotnet-install.sh -o .tools/dotnet-install.sh
  bash .tools/dotnet-install.sh --channel 10.0 --install-dir "$DOTNET_ROOT" --no-path
fi
dotnet restore backend/PantryPal.slnx
if [ ! -x .tools/bin/dotnet-ef ]; then dotnet tool install dotnet-ef --version 10.0.15 --tool-path .tools/bin; fi
npm exec --yes --cache "$PANTRYPAL_ROOT/.cache/npm" --package npm@11.21.3 -- npm ci --prefix frontend/pantrypal-web --cache "$PANTRYPAL_ROOT/.cache/npm" --no-audit --no-fund
npm exec --yes --cache "$PANTRYPAL_ROOT/.cache/npm" --package npm@11.21.3 -- npm ci --prefix mcp-server --cache "$PANTRYPAL_ROOT/.cache/npm" --no-audit --no-fund
printf '\nDependencies are ready. Run bash scripts/dev.sh to open your local kitchen.\n'
