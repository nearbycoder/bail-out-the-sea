#!/bin/bash
[ -n "$BAIL_HEAVY" ] || { export BAIL_HEAVY=1; exec nice -n 15 flock /tmp/bail-heavy.lock "$0" "$@"; }   # one compile, bake or render of this project at a time, as in models/build.sh
# Builds models/keyart.blood and path-traces it:  models/keyart.sh [cover|icon|both]    SIZE=960x540 SPP=16 for a quick look (then build/keyart/try-*.png)
# KEEP=1 copies finished pictures to site/assets and models/art. The table below says where everything stands (see models/keyart.blood); changing it needs no compiling.
R="$(cd "$(dirname "$0")/.." && pwd)"; M="$R/build/ram/bs"; [ -d "$M" ] || M="$R/build/bloodshot"; B="$R/build/ram/bs-keyart"; T=bail_keyart; O="$R/build/keyart"; W="${1:-both}"
if [ ! -f "$B/.ready" ]; then mkdir -p "$B"; (cd "$M" && tar --exclude=./.toolchain --exclude="./target/bail_*" --exclude=./target/celadon --exclude=./.git --exclude="./src/examples/studies/*" -cf - .) | tar -C "$B" -xf -; ln -sfn "$(readlink -f "$M/.toolchain")" "$B/.toolchain"; touch "$B/.ready"; fi
D="$B/src/examples/studies/$T"; mkdir -p "$D" "$O"
if [ ! -x "$B/target/$T" ] || ! cmp -s "$R/models/keyart.blood" "$D/main.blood"; then
  cp "$R/models/keyart.blood" "$D/main.blood"; export BLOOD_CACHE_DIR="${BLOOD_CACHE_DIR:-$R/build/ram/cache-keyart}"
  (cd "$B" && ./scripts/bloodshot build "$T" 2>&1 | grep -vE '^(ok|note):' | head -60; exit "${PIPESTATUS[0]}") || { rm -f "$D/main.blood"; exit 1; }
fi
S="$(mktemp -d "$O/.s.XXXX")"; trap 'rm -rf "$S"' EXIT
# A finer moon than the game's, made here only: it must not stay in build/models, or tools/pack.sh would put it into the game.
[ -f "$O/moon_art.bsm" ] || { "$R/models/build.sh" cosmos moon_art && mv "$R/build/models/moon_art.bsm" "$O/"; } || exit 1
mkdir "$S/m"; ln -s "$R"/build/models/*.bsm "$S/m/"; ln -sf "$O/moon_art.bsm" "$S/m/"
# The water in the icon's bucket is fixed at (0.235, 1.495, 0.10), r 0.198, in keyart.blood.
# +X is the LEFT of the picture (the camera looks along +Z), +Y up, metres. Sea level is 0. Houses are sunk to their attics.
cat > "$S/scene" <<'T'
0 cam 0 1.25 0  0 12.4 60  7.2 0.024 0.029 1.42
0 fog 0.0003 0.0016 40 0.45 0.90 0.66 0.50
0 sun -0.90 -0.26 0.34 1.2 8.6 5.3 2.7
0 turned boat 1.0 2.0 24 -1.45 -0.26 7.2
0 thing hero 1.0 142 -1.35 -0.09 7.15 140 -0.06
0 thing pail0 1.15 30 -1.69 1.465 6.84
0 thing moon_art 64 186 88 187 430
0 turned chimney_stack 1.15 -5 30 5.0 -1.55 12.5
0 thing gull 1.0 60 5.1 2.40 12.5
0 thing house_a 1.0 200 -12.6 -9.6 19
0 thing house_c 1.0 165 -16.5 -10.3 31
0 thing house_e 1.0 190 -25 -11.4 46
0 thing house_f 1.0 150 -24 -9.0 62
0 thing house_b 1.0 215 23 -7.6 34
0 thing cathedral 1.0 212 43 -17.0 74
0 thing house_d 1.0 170 1.0 -5.0 88
0 thing house_a 1.0 185 -27 -9.0 78
0 thing lighthouse 1.0 0 -4.5 -9.0 118
0 thing gull 1.0 60 3.2 6.2 24
0 thing gull 1.0 80 -4.4 7.9 31
0 thing gull 1.0 40 -7.4 9.6 36
0 thing gull 1.0 95 12.0 6.1 40
1 cam 0.06 1.275 3.5  0.03 1.315 0  3.4 0.024 0.040 1.30
1 sun -0.80 -0.42 -0.62 1.2 7.6 4.9 2.7
1 thing hero 1.0 -8 -0.22 0.155 0 140 -0.06
1 thing moon_art 1.5 12 0.20 1.575 -3.4
1 thing pail0 1.22 20 0.235 1.722 0.10
1 thing cathedral_far 0.0072 200 0.235 1.455 0.10
T
# The chain: links end to end from the shackle under the moon into the sea, every other one a quarter turned.
awk 'BEGIN { k = 1.9; r = 64; y = 187 - 1.292 * r - 4.7 * k; for (i = 0; y > -14 * k; i++) { print "0 thing link", k, (i % 2 ? 10 : 100), 88, y, 430; y -= 9.4 * k } }' >> "$S/scene"
export BAIL_SCENE="$S/scene" BAIL_DIR="$S/m" BAIL_MATS="$R/models/materials.txt" BAIL_SPP="${SPP:-96}"; P="${SIZE:+try-}"; cd "$B" || exit 1
shoot() { # name, frame, size, grade
  ./target/$T --size "$3" --scale 1 --stills "$S" --at "$2" 2>&1 | grep -v '^info'; [ -f "$S/$2.png" ] || { echo "$1: could not be drawn"; return 1; }
  ffmpeg -v error -y -i "$S/$2.png" -vf "$4" "$O/$P$1.png"; [ -z "$KEEP" ] || [ -n "$SIZE" ] || { mkdir -p "$R/models/art"; cp "$O/$1.png" "$R/models/art/"; cp "$O/$1.png" "$R/site/assets/"; }
}
[ "$W" = icon ] || shoot cover f0 "${SIZE:-2560x1440}" "eq=contrast=1.06:saturation=1.18"
[ "$W" = cover ] || shoot icon f1 "${ISIZE:-1024x1024}" "eq=contrast=1.05:saturation=1.12"
ls -la "$O"/*.png
