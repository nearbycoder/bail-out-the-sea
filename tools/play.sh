#!/bin/bash
# Drives the real game (the Linux test player) without a window and takes its picture:
#   tools/play.sh "at 12; wait 3; shot streets"  [-screen-width 1280 -screen-height 720] [-fps 30] ...   -> build/play/*.png    (commands: Scripts/Dev/Driver.cs)
#   SIZE=390x844 for another window, OUT=folder, BUILD=1 builds the player first (tools/dev.sh)
R="$(cd "$(dirname "$0")/.." && pwd)"; [ "${BUILD:-0}" = 1 ] && { "$R/tools/dev.sh" || exit 1; }; S="${SIZE:-1600x900}"; O="${OUT:-$R/build/play}"; L="$R/build/logs/play-$$.log"; mkdir -p "$O" "$R/build/logs"
P=$(ls -t "$R"/build/dev/*.x86_64 "$R"/build/ram/dev/*.x86_64 2>/dev/null | head -1); [ -n "$P" ] || { echo "no player: tools/dev.sh"; exit 1; }
for n in 144 145 146 147 148 149; do exec 8>"/tmp/bail-x$n.lock"; flock -n 8 && break; n=; done; [ -n "$n" ] || { echo "all displays are busy, try again"; exit 4; }
timeout "${LIMIT:-240}" xvfb-run -n $n -s "-screen 0 ${S}x24" "$P" -force-vulkan -screen-fullscreen 0 -screen-width "${S%x*}" -screen-height "${S#*x}" -logFile "$L" -out "$O" -do "$@" >/dev/null 2>&1; X=$?
grep -aE "^TEST|Exception|^Error|Shader error" "$L" | awk '!s[$0]++' | head -${MAX:-60}; echo "exit $X, pictures in $O, log $L"; exit $X
