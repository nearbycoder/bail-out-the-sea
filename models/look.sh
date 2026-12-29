#!/bin/bash
[ -n "$BAIL_HEAVY" ] || { export BAIL_HEAVY=1; exec nice -n 15 flock /tmp/bail-heavy.lock "$0" "$@"; }   # one compile, bake or render of this project at a time: four games share the machine
# Path-traces models that models/build.sh has made and writes build/look/<name>.png: four views under a warm sun.
#   models/look.sh barrel tram        SPP=64 models/look.sh hero (finer)        models/look.sh (every model that has no up-to-date picture)
R="$(cd "$(dirname "$0")/.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; D="$B/src/examples/studies/bail_look"; X="$B/target/bail_look"; O="$R/build/look"; S="$R/models/look/look.blood"
mkdir -p "$O" "$D" "$R/build/pipeline"; W="$R/build/ram"; [ -d "$W" ] || W="$R/build/pipeline"   # build/ram is memory, if somebody has made it
exec 8>"$R/build/pipeline/look.lock"; flock 8
if [ ! -x "$X" ] || ! cmp -s "$S" "$D/main.blood"; then
  cp "$S" "$D/main.blood"; (cd "$B" && ./scripts/bloodshot build bail_look 2>&1 8>&- | grep -vE '^(ok|note):' | head -${MAX:-60}; exit "${PIPESTATUS[0]}") || { rm -f "$D/main.blood"; exit 1; }
fi
flock -u 8; exec 8>&-
if [ $# = 0 ]; then for f in "$R"/build/models/*.bsm; do n=$(basename "$f" .bsm); [ "$O/$n.png" -nt "$f" ] || set -- "$@" "$n"; done; fi
[ $# -gt 0 ] || { echo "nothing new to look at"; exit 0; }
one() {
  n="$1"; M="$R/build/models/$n.bsm"; [ -f "$M" ] || { echo "$n: no build/models/$n.bsm (models/build.sh first)"; return 1; }
  T=$(mktemp -d "$W/look.XXXXXX"); T0=$(date +%s%N)
  # Three at a time: the graphics chip is shared, more at once is slower for everybody.
  while :; do for s in 1 2 3; do exec 7>"$W/look.slot$s"; flock -n 7 && break 2; exec 7>&-; done; sleep .5; done
  cd "$B"; BAIL_SPP="${SPP:-20}" BAIL_BSM="$M" BAIL_MATS="$R/models/materials.txt" "$X" --size 800x450 --scale 1 --stills "$T" --at f0,f1,f2,f3 > "$T/log" 2>&1 7>&-; exec 7>&-
  [ -f "$T/f3.png" ] || { echo "$n: could not be drawn"; grep -v '^info' "$T/log" | tail -5; rm -rf "$T"; return 1; }
  IFS='|' read -r _ w h d t p bad <<< "$(grep '^info' "$T/log" | head -1)"
  L=$(printf '%s   %.2f x %.2f x %.2f m (w h d)   %s triangles   %s parts' "$n" "$w" "$h" "$d" "$t" "$p"); [ -n "$bad" ] && L="$L   UNKNOWN MATERIAL$bad"
  ffmpeg -v error -y -i "$T/f0.png" -i "$T/f1.png" -i "$T/f2.png" -i "$T/f3.png" -filter_complex "[0][1][2][3]xstack=inputs=4:layout=0_0|w0_0|0_h0|w0_h0,drawtext=text='$L':x=16:y=14:fontsize=22:fontcolor=white:box=1:boxcolor=black@0.45:boxborderw=8" "$T/s.png" && mv "$T/s.png" "$O/$n.png"
  echo "build/look/$L   $(( ($(date +%s%N) - T0) / 1000000 )) ms"; rm -rf "$T"
}
export -f one; export R B X O W
if [ $# = 1 ]; then one "$1"; else printf '%s\n' "$@" | xargs -P 3 -I{} bash -c 'one {}'; fi
