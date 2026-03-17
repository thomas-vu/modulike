#!/bin/sh

set -eu

script_dir="$(CDPATH='' cd -- "$(dirname "$0")" && pwd)"
repo_root="$(CDPATH='' cd -- "$script_dir/../../.." && pwd)"

export DOTNET_CLI_HOME="$repo_root/.dotnet-cli"
export NUGET_PACKAGES="$repo_root/.nuget/packages"
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export PATH="$repo_root/.dotnet:$PATH"

if [ "${1:-}" = "dotnet" ]; then
  shift
fi

exec "$repo_root/.dotnet/dotnet" "$@"
