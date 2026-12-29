#!/bin/bash
# Films the real game frame by frame: tools/film.sh <name> <seconds> "<driver commands before the camera rolls>"   -> build/captures/<name>.mp4 (1920x1080, 60 fps, no sound)
R="$(cd "$(dirname "$0")/.." && pwd)"; N="$1"; S="$2"; C="$3"; O="$R/build/captures"; mkdir -p "$O"; F="${FPS:-60}"
SIZE="${SIZE:-1920x1080}" OUT="$O" LIMIT="${LIMIT:-900}" "$R/tools/play.sh" "$C; film $N $S${AFTER:+; $AFTER}" -fps "$F" || exit 1
ffmpeg -y -loglevel error -framerate "$F" -i "$O/$N/%05d.jpg" -c:v libx264 -crf 15 -preset fast -pix_fmt yuv420p "$O/$N.mp4" && rm -rf "$O/$N" && ls -la "$O/$N.mp4"
