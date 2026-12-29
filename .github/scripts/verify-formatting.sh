#!/usr/bin/env bash
# Fails when ReSharper CleanupCode would change a file.
#
# Usage: verify-formatting.sh [base]
#   base  Commit to compare HEAD with; only the C# files that differ from it are checked.
#         Without it, the whole solution is checked.
set -euo pipefail

base="${1:-}"
options=(--profile="Built-in: Full Cleanup")

if [[ -n "$base" ]]; then
  # Assigned on its own so that an unknown base stops the script instead of looking like an empty list.
  changed=$(git -c core.quotePath=false diff --name-only --diff-filter=d "$base" HEAD -- '*.cs')
  if [[ -z "$changed" ]]; then
    # CleanupCode fails when it finds nothing to clean.
    echo "No changed C# files to check."
    exit 0
  fi

  printf 'Checking changed C# files:\n%s\n' "$changed"
  options+=(--include="${changed//$'\n'/;}")
fi

dotnet jb cleanupcode "${options[@]}" Sylphie.slnx
git diff --exit-code
