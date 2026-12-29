#!/bin/bash
[ -f "$(dirname "$0")/../docs/requests/STOP-TIME.md" ] && echo "main session: new stop time 11:54, see docs/requests/STOP-TIME.md"
# Drives the real game (the Linux test player) without a window and takes its picture:
#   tools/play.sh "at 12; wait 3; shot streets"  [-fps 30] ...   -> build/play/*.png    (commands: game/Assets/Scripts/Dev/Driver.cs)
#   SIZE=390x844 for another window, OUT=folder, BUILD=1 builds the player first (tools/dev.sh), PLAYER=another player, LIMIT=seconds, LOUD=1 for sound
R="$(cd "$(dirname "$0")/.." && pwd)"; [ "${BUILD:-0}" = 1 ] && { "$R/tools/dev.sh" || exit 1; }; S="${SIZE:-1600x900}"; O="$(realpath -m "${OUT:-$R/build/play}")"; L="$(realpath -m "$R/build/logs")/play-$$.log"; mkdir -p "$O" "$R/build/logs/"
P="${PLAYER:-$(ls -t "$R"/build/dev/*.x86_64 "$R"/build/ram/dev/*.x86_64 2>/dev/null | head -1)}"; [ -x "$P" ] || { echo "no player: tools/dev.sh"; exit 1; }
# At most three players at a time; each runs from its own hard-linked copy, so a build that finishes meanwhile disturbs nobody.
while :; do for n in 1 2 3; do exec 8>"/tmp/bail/play.$n"; flock -n 8 && break 2; done; sleep 1; done
C="/tmp/bail/run-$$"; cp -al "$(dirname "$P")" "$C" 2>/dev/null || cp -a "$(dirname "$P")" "$C"; P="$C/$(basename "$P")"; trap 'rm -rf "$C"' EXIT
Q="$(mktemp /tmp/bail/silent.XXXX)"; printf 'pcm.!default { type null }\nctl.!default { type null }\n' > "$Q"; E=(); [ "${LOUD:-0}" = 1 ] || E=(PULSE_SERVER=unix:/nonexistent PIPEWIRE_REMOTE=nonexistent ALSA_CONFIG_PATH="$Q")
W="${S%x*}" H="${S#*x}" nice -n 19 "$R/tools/nested.sh" timeout -k 5 "${LIMIT:-240}" env "${E[@]}" "$P" -force-vulkan -screen-fullscreen 0 -screen-width "${S%x*}" -screen-height "${S#*x}" -logFile "$L" -out "$O" -do "$@" >/dev/null 2>&1 8>&-; X=$?; rm -f "$Q"
grep -aE "^TEST|Exception|^Error|Shader error" "$L" | awk '!s[$0]++' | head -${MAX:-60}; echo "exit $X, pictures in $O, log $L"; exit $X
