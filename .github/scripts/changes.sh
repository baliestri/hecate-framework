#!/usr/bin/env bash
# Finds which parts of CI a change needs, and writes them as outputs of a step: inspect, linux, and windows.
# A path that is not listed here needs the build and the tests in both systems.
#
# Usage: changes.sh [base]
#   base  Commit to compare HEAD with. Without it, everything runs.
set -euo pipefail

base="${1:-}"
inspect=false
linux=false
windows=false

if [[ -z "$base" ]]; then
  inspect=true
  linux=true
  windows=true
else
  # Assigned on its own so that an unknown base stops the script instead of looking like an empty list. Without renames,
  # so that the old path of a file that moved counts too.
  changed=$(git -c core.quotePath=false diff --name-only --no-renames "$base" HEAD)
  printf 'Changed files:\n%s\n' "$changed"
  while IFS= read -r path; do
    case "$path" in
    '') ;;
    *.cs | .github/workflows/ci.yml | .github/scripts/changes.sh)
      inspect=true
      linux=true
      windows=true
      ;;
    .github/scripts/inspect.sh | .github/scripts/verify-formatting.sh | dotnet-tools.json) inspect=true ;;
    # Only Linux uses devenv, and the tests read the pages of the showcases, which are the same in both systems.
    devenv.* | .github/actions/setup-devenv/* | wiki/prototypes/*.md) linux=true ;;
    # Only Linux checks the packages, which have these files, and the example of the README.
    .github/scripts/pack-and-verify.sh | PACKAGE.md | LICENSE.md | README.md | docs/brand/icon-128.png) linux=true ;;
    # What only the lint looks at, or nothing does.
    wiki/* | docs/* | eng/* | CHANGELOG.md | CONTRIBUTING.md | SECURITY.md) ;;
    cliff.toml | mise.toml | .github/CODEOWNERS | .github/workflows/release.yml | .github/scripts/next-version.sh) ;;
    # The site has a workflow of its own.
    site/* | .github/workflows/site.yml) ;;
    *)
      linux=true
      windows=true
      ;;
    esac
  done <<<"$changed"
fi

printf 'inspect=%s\nlinux=%s\nwindows=%s\n' "$inspect" "$linux" "$windows" | tee -a "${GITHUB_OUTPUT:-/dev/null}"
