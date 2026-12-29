#!/bin/bash
# Builds models/keyart.blood and path-traces it:  models/keyart.sh [cover|icon|both]    SIZE=640x360 SPP=8 for a quick look (then build/keyart/try-*.png)
R="$(cd "$(dirname "$0")/.." && pwd)"; M="$R/build/ram/bs"; [ -d "$M" ] || M="$R/build/bloodshot"; B="$R/build/ram/bs-keyart"; T=bail_keyart; O="$R/build/keyart"; W="${1:-both}"
if [ ! -f "$B/.ready" ]; then mkdir -p "$B"; (cd "$M" && tar --exclude=./.toolchain --exclude="./target/bail_*" --exclude=./target/celadon --exclude=./.git --exclude="./src/examples/studies/*" -cf - .) | tar -C "$B" -xf -; ln -sfn "$(readlink -f "$M/.toolchain")" "$B/.toolchain"; touch "$B/.ready"; fi
D="$B/src/examples/studies/$T"; mkdir -p "$D" "$O"; cmp -s "$R/models/keyart.blood" "$D/main.blood" || cp "$R/models/keyart.blood" "$D/main.blood"
export BLOOD_CACHE_DIR="${BLOOD_CACHE_DIR:-$R/build/ram/cache-keyart}"; cd "$B" && ./scripts/bloodshot build "$T" 2>&1 | grep -vE '^(ok|note):' | head -60; [ "${PIPESTATUS[0]}" = 0 ] || exit 1
export BAIL_DIR="$R/build/models" BAIL_MATS="$R/models/materials.txt" BAIL_SPP="${SPP:-96}"; S="$(mktemp -d "$O/.s.XXXX")"
[ "$W" = icon ] || { ./target/$T --size "${SIZE:-2560x1440}" --scale 1 --stills "$S" --at f0 2>&1 | grep -v '^info' ; mv "$S/f0.png" "$O/${SIZE:+try-}cover.png"; }
[ "$W" = cover ] || { ./target/$T --size "${ISIZE:-1024x1024}" --scale 1 --stills "$S" --at f1 2>&1 | grep -v '^info'; mv "$S/f1.png" "$O/${SIZE:+try-}icon.png"; }
rm -rf "$S"; ls -la "$O"
