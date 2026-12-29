#!/bin/bash
[ -n "$BAIL_HEAVY" ] || { export BAIL_HEAVY=1; exec nice -n 15 flock /tmp/bail-heavy.lock "$0" "$@"; }   # one compile, bake or render of this project at a time: four games share the machine
# Compiles one model file with the kit and writes build/models/*.bsm:  models/build.sh town [model names]   (no names: all of them)
# Every file builds in its own light bloodshot checkout in memory (build/ram/bs-<file>), so nobody waits for anybody. DO NOT copy the bloodshot checkout yourself: the disk is overloaded, a copy takes minutes.
R="$(cd "$(dirname "$0")/.." && pwd)"; F="$1"; shift; O="$R/build/models"; T="bail_$F"; [ -f "$R/models/$F.blood" ] || { echo "no models/$F.blood"; exit 2; }
M="$R/build/ram/bs"; [ -d "$M" ] || M="$R/build/bloodshot"; B="${BLOODSHOT:-$R/build/ram/bs-$F}"
if [ ! -f "$B/.ready" ]; then mkdir -p "$B"; (cd "$M" && tar --exclude=./.toolchain --exclude="./target/bail_*" --exclude=./target/celadon --exclude=./.git --exclude="./src/examples/studies/*" -cf - .) | tar -C "$B" -xf -; ln -sfn "$(readlink -f "$M/.toolchain")" "$B/.toolchain"; touch "$B/.ready"; fi
D="$B/src/examples/studies/$T"; mkdir -p "$D" "$O"; for f in kit run "$F"; do sed "s/namespace bloodshot\.bail\b/namespace bloodshot.$T/" "$R/models/$f.blood" > "$D/$([ $f = run ] && echo main || echo $f).blood.new"; done
for f in "$D"/*.new; do cmp -s "$f" "${f%.new}" && rm "$f" || mv "$f" "${f%.new}"; done
export BLOOD_CACHE_DIR="${BLOOD_CACHE_DIR:-$R/build/ram/cache-$F}"   # not on the disk, which is overloaded
cd "$B" && ./scripts/bloodshot build "$T" 2>&1 | grep -vE '^(ok|note):' | head -${MAX:-60}; [ "${PIPESTATUS[0]}" = 0 ] || exit 1
if [ $# -gt 0 ]; then printf "%s\n" "$@"; else "./target/$T" . list 2>&1; fi | xargs -P 4 -n 1 "./target/$T" "$O" 2>&1
