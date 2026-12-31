#!/usr/bin/env bash
# Writes the PNG and the JSON of each drawing of the village, from its .aseprite file.
#
#   ./src/prototype/Prototype.Hd2d/Assets/export_images.sh <aseprite>
#
# <aseprite> is the program, which may be the one of Windows. The same drawings always give the same bytes.
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "usage: $0 <aseprite>" >&2
  exit 2
fi

aseprite=$1
assets=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)

# Writes a sheet with the given number of frames in each row, and a JSON that says how long each one appears.
export_sheet() {
  "$aseprite" -b "$1.aseprite" --sheet-type rows --sheet-columns "$2" --sheet "$1.png" \
    --format json-array --list-tags --data "$1.json" </dev/null >/dev/null
}

cd "$assets/Characters"
# Each row is a view.
export_sheet walker 6
export_sheet villagers 2

cd "$assets/Plants"
export_sheet plants 4

cd "$assets/Effects"
export_sheet flame 8
"$aseprite" -b effects.aseprite --save-as effects.png </dev/null >/dev/null

# The images of the models have one frame.
cd "$assets/Models"
for drawing in *.aseprite; do
  "$aseprite" -b "$drawing" --save-as "${drawing%.aseprite}.png" </dev/null >/dev/null
done
