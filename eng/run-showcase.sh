#!/usr/bin/env bash
# Publishes one showcase for Windows and opens it. The first argument is its name, such as "lighting",
# and the others go to the showcase.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
name="${1:?Usage: run-showcase.sh NAME [OPTIONS]}"
shift

project="$(find "$root/src/prototype" -maxdepth 2 -iname "Prototype.$name.csproj")"
if [[ -z $project ]]; then
  echo "No showcase is called $name." >&2
  exit 1
fi

output="$root/artifacts/prototype-${name,,}"
dotnet publish "$project" --configuration Release --runtime win-x64 --self-contained --output "$output"
"$output/$(basename "$project" .csproj).exe" "$@"
