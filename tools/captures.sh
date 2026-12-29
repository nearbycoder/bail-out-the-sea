#!/bin/bash
# Pictures for the site, the press kit and docs/graphics from the real game:
#   tools/captures.sh lab [01 07 ...]   the on/off pairs of the graphics lab      tools/captures.sh site [act-1 hero ...]
#   PUT=1 also puts them in place (press/put.mjs). Without it they only land in build/play/lab and build/play/site: look at them first.
R="$(cd "$(dirname "$0")/.." && pwd)"; W="$1"; shift; O="$R/build/play/$W"; mkdir -p "$O"; declare -A C

if [ "$W" = lab ]; then        # what comes before the picture; the number is the technique
  # `look` holds the camera where it is told until `cam work`; the wait lets the crane put the mouths down first
  C[01]="at 47.6; wait 9; look 60,20,-10 160,30,120 40; wait .5"                    C[02]="at 47.6; wait 9; look @5,3,0 @9,-1,6 45; wait .5"
  C[03]="at 47.6; wait 11; look @-3,2.2,4 @3,0.6,14 45; wait .5"                    C[04]="at 37.6; wait 9; look @0,3.2,9 @4,1,14 48; wait .5"
  C[05]="at 47.6; wait 9; look @8,9,4 @24,0,14 45; wait .5"                         C[06]="cam work; at 120; wait 9"
  C[07]="cam work; at 44; wait 9"                                                   C[08]="at 47.6; wait 9; look @0,8,-4 @2,-3,6 40; wait .5"
  C[09]="cam work; at 240; wait 9; look @-6,1.6,-3 @0,1.2,0 30; wait .5"            C[10]="cam work; at 240; wait 9"
  C[11]="cam work; at 340; wait 9"                                                  C[12]="cam work; at 4; wait 9"
  S="hud off"; for k in "${@:-01 02 03 04 05 06 07 08 09 10 11 12}"; do for n in $k; do S="$S; ${C[$n]}; pair $n $((10#$n - 1))"; done; done
else
  C[hero]="at 0; wait 4"; C[act-1]="at 24; wait 4"; C[act-2]="at 47; wait 4"; C[act-3]="at 110; wait 4"; C[act-4]="at 340; wait 4"; C[act-5]="at 760; wait 4"
  C[shot-1]="at 20; wait 4"; C[shot-2]="at 44; wait 4"; C[shot-3]="at 330; wait 4"; C[shot-4]="at 800; wait 4"
  S="hud off"; for k in "${@:-hero act-1 act-2 act-3 act-4 act-5 shot-1 shot-2 shot-3 shot-4}"; do for n in $k; do S="$S; ${C[$n]}; shot $n"; done; done
fi
SIZE="${SIZE:-1920x1080}" OUT="$O" LIMIT="${LIMIT:-600}" "$R/tools/play.sh" "$S" || exit 1
[ "${PUT:-0}" = 1 ] || exit 0
for k in ${*:-${!C[@]}}; do if [ "$W" = lab ]; then for s in on off; do node "$R/press/put.mjs" "graphics/$k-$s" "$O/$k-$s.png"; done; else node "$R/press/put.mjs" "$k" "$O/$k.png"; fi; done
