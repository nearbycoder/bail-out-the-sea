#!/bin/bash
# The Linux test player from a copy of the project (build/twin/dev), one build at a time: tools/dev.sh   -> build/dev/
R="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$R/build/twin/"; exec 7>"$R/build/twin/.dev.lock"; flock 7; D="$R/build/twin/dev"; mkdir -p "$D"
"$R/tools/check.sh" || exit 1
rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude '*.csproj' --exclude '*.slnx' --exclude /NuGet.config --exclude /global.json "$R/game/" "$D/"
PROJ="$D" LOG="$R/build/logs/dev.log" XVFB_NUM=142 "$R/tools/unity.sh" Dev.Run 7>&-
