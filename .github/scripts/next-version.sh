#!/usr/bin/env bash
# Prints the version of the next release, vYYYY.M.N, where N counts the releases of the month from 0. The tags of the
# repository are the releases that exist.
#
# Usage: next-version.sh [version]
#   version  Version asked for instead. It is checked and printed: it must be new and newer than every release.
#
# RELEASE_MONTH, as YYYY-MM, stands for the current month.
set -euo pipefail

requested="${1:-}"
pattern='^v[0-9]{4}\.([1-9]|1[0-2])\.(0|[1-9][0-9]*)$'
# Assigned on its own so that a failure of Git stops the script instead of looking like no release.
tags=$(git tag -l 'v*')
releases=$(grep -E "$pattern" <<<"$tags" | sort -V || true)
latest=$(tail -n 1 <<<"$releases")

if [[ -n "$requested" ]]; then
  if [[ ! "$requested" =~ $pattern ]]; then
    echo "'${requested}' is not a version such as v2027.1.0." >&2
    exit 1
  fi
  if [[ -n "$latest" ]]; then
    newest=$(printf '%s\n%s\n' "$latest" "$requested" | sort -V | tail -n 1)
    if [[ "$requested" == "$latest" || "$newest" != "$requested" ]]; then
      echo "'${requested}' must be newer than the latest release, ${latest}." >&2
      exit 1
    fi
  fi
  echo "$requested"
  exit 0
fi

month="${RELEASE_MONTH:-$(date -u +%Y-%m)}"
year="${month%-*}"
prefix="v${year}.$((10#${month#*-}))."
number=0
while read -r release; do
  if [[ "$release" == "$prefix"* ]] && ((${release#"$prefix"} >= number)); then
    number=$((${release#"$prefix"} + 1))
  fi
done <<<"$releases"

echo "${prefix}${number}"
