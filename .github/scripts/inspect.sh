#!/usr/bin/env bash
# Fails when ReSharper InspectCode reports anything. The solution must already be built in Debug.
set -euo pipefail

report=artifacts/inspection/inspectcode.sarif
mkdir -p "$(dirname "$report")"
dotnet jb inspectcode Sylphie.slnx --output="$report" --format=Sarif --no-build --properties:Configuration=Debug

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
