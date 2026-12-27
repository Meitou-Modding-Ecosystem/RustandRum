#!/usr/bin/env bash
# Makes the bonedog's pictures: items/buildings/rr_dog_*.mesh and their one texture, rr_dog_d.dds, rr_dog_n.dds and rr_dog_m.dds.
# tools/PortraitArt/build.sh <fonts folder>, with the fonts tools/LedgerArt/draw.js wants, Playwright and the .NET SDK.
set -euo pipefail
here="$(cd "$(dirname "$0")/../.." && pwd)"; work="$(mktemp -d)"; to="$here/ThreeLeggedBonedog/items/buildings"
node "$here/tools/PortraitArt/portrait.js" "$1" "$work/Structures"
dotnet run --project "$here/tools/StructureImport" -c Release -- "$work/Structures" "$work/Dog"
for m in sketch portrait framed board; do cp "$(find "$work/Dog" -name "*$m*.mesh")" "$to/rr_dog_$m.mesh"; done
for t in d n m; do cp "$(find "$work/Dog" -name "*sketch*_$t.dds")" "$to/rr_dog_$t.dds"; done
echo "$work"
