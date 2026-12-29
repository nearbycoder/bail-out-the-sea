#!/bin/bash
# Imports the project for one group of targets before a build needs it:  tools/warm.sh <web|android|desktop> <WebGL|Android|Linux64>
# Outside the heavy lock, because nothing here is IL2CPP: the locked part of the build is then only the build.
R="$(cd "$(dirname "$0")/.." && pwd)"; D="$R/build/twin/$1"; exec 8>"$R/build/twin/.$1.lock"; flock 8; mkdir -p "$D"
for i in $(seq 1 40); do "$R/tools/check.sh" >/dev/null 2>&1 && break; sleep 8; done
rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude '*.csproj' --exclude '*.slnx' --exclude /NuGet.config --exclude /global.json "$R/game/" "$D/"
EDITORS="${EDITORS:-6}" PROJ="$D" LOG="$R/build/logs/warm-$1.log" XVFB_NUM="${XVFB_NUM:-145}" "$R/tools/unity.sh" Kit.EditorTools.Setup.Run -buildTarget "$2" 8>&-
