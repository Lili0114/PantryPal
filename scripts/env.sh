#!/usr/bin/env bash
umask 077
PANTRYPAL_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export PANTRYPAL_ROOT
export DOTNET_ROOT="$PANTRYPAL_ROOT/.tools/dotnet"
export DOTNET_CLI_HOME="$PANTRYPAL_ROOT/.local/dotnet-home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export NUGET_PACKAGES="$PANTRYPAL_ROOT/.cache/nuget"
export PLAYWRIGHT_BROWSERS_PATH="$PANTRYPAL_ROOT/.cache/playwright"
export npm_config_cache="$PANTRYPAL_ROOT/.cache/npm"
export PATH="$PANTRYPAL_ROOT/.tools/dotnet:$PANTRYPAL_ROOT/.tools/bin:$PATH"
export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
export DataProtection__Path="$PANTRYPAL_ROOT/.local/keys"
