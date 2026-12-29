#!/bin/bash
[ -n "$BAIL_HEAVY" ] || { export BAIL_HEAVY=1; exec nice -n 15 flock /tmp/bail-heavy.lock "$0" "$@"; }   # one compile, bake or render of this project at a time: four games share the machine
# Bakes the surface atlas:  models/surfaces.sh [layer numbers]   (none: all twenty). The water sheets: python models/surfaces_water.py
# Blood makes the layers (build/surfaces/N.raw); surfaces.py packs them into game/Assets/Art/Surface.png and Bump.png.
# Builds in its own light bloodshot checkout in memory, like build.sh, so nobody waits for anybody.
R="$(cd "$(dirname "$0")/.." && pwd)"; T=bail_surfaces; O="$R/build/surfaces"; mkdir -p "$O"
M="$R/build/ram/bs"; [ -d "$M" ] || M="$R/build/bloodshot"; B="${BLOODSHOT:-$R/build/ram/bs-surfaces}"
if [ ! "$B" -ef "$M" ] && [ ! -f "$B/.ready" ]; then mkdir -p "$B"; (cd "$M" && tar --exclude=./.toolchain --exclude="./target/bail_*" --exclude=./target/celadon --exclude=./.git --exclude="./src/examples/studies/*" -cf - .) | tar -C "$B" -xf -; ln -sfn "$(readlink -f "$M/.toolchain")" "$B/.toolchain"; touch "$B/.ready"; fi
D="$B/src/examples/studies/$T"; mkdir -p "$D"; cmp -s "$R/models/surfaces.blood" "$D/main.blood" || cp "$R/models/surfaces.blood" "$D/main.blood"
export BLOOD_CACHE_DIR="${BLOOD_CACHE_DIR:-$R/build/ram/cache-surfaces}"
cd "$B" && ./scripts/bloodshot build "$T" 2>&1 | grep -vE '^(ok|note):' | head -${MAX:-60}; [ "${PIPESTATUS[0]}" = 0 ] || exit 1
[ -n "$ONLY_BUILD" ] && exit 0
if [ $# -gt 0 ]; then printf "%s\n" "$@"; else seq 0 19; fi | xargs -P 6 -n 1 "./target/$T" "$O" && "$R/build/venv/bin/python" "$R/models/surfaces.py" "$@"
