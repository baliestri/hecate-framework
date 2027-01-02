#!/usr/bin/env bash
# Fails when ReSharper InspectCode reports anything. The solution must already be built in Debug.
#
# Usage: inspect.sh [base]
#   base  Commit to compare HEAD with; only the C# files that differ from it are inspected.
#         Without it, every C# file of the solution is inspected.
set -euo pipefail

base="${1:-}"
report=artifacts/inspection/inspectcode.sarif
mkdir -p "$(dirname "$report")"
options=(--output="$report" --format=Sarif --no-build --properties:Configuration=Debug)

if [[ -n "$base" ]]; then
  # Assigned on its own so that an unknown base stops the script instead of looking like an empty list.
  changed=$(git -c core.quotePath=false diff --name-only --diff-filter=d "$base" HEAD -- '*.cs')
  if [[ -z "$changed" ]]; then
    echo "No changed C# files to inspect."
    exit 0
  fi

  printf 'Inspecting changed C# files:\n%s\n' "$changed"
  # Without the analysis of the whole solution, which takes most of the time. Only it finds public members that nothing
  # uses: hecate:inspect and the inspection without a base still do.
  options+=(--no-swea --include="${changed//$'\n'/;}")
else
  # Without this, it also inspects the shaders, and does not know what is new in HLSL 2021, such as select. The build
  # already checks them with dxc, where warnings are errors.
  options+=(--include='**/*.cs')
fi

dotnet jb inspectcode "${options[@]}" Hecate.slnx

count=$(jq '[.runs[].results[]] | length' "$report")
if ((count != 0)); then
  # One annotation of GitHub Actions for each finding.
  jq -r '.runs[].results[]
    | .locations[0].physicalLocation as $place
    | "::error file=\($place.artifactLocation.uri),line=\($place.region.startLine // 1)::[\(.ruleId)] \(.message.text)"' \
    "$report"
  echo "InspectCode reported ${count} finding(s)." >&2
  exit 1
fi
