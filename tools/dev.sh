#!/bin/bash
# The Linux test player from a copy of the project (build/twin/dev), one build at a time: tools/dev.sh   -> build/dev/
# Callers share builds: if a build that already holds your edits finished while you waited, you get that one.
R="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$R/build/twin/" "$R/build/logs/"; ASK=$(date +%s%N); exec 7>"$R/build/twin/.dev.lock"; flock 7; D="$R/build/twin/dev"; mkdir -p "$D"
[ -f "$R/build/twin/.dev.from" ] && [ "$(cat "$R/build/twin/.dev.from")" -gt "$ASK" ] && { echo "shared: another caller's build has your edits"; tail -${MAX:-15} "$R/build/logs/dev.last"; exit "$(cat "$R/build/twin/.dev.exit")"; }
FROM=$(date +%s%N); "$R/tools/check.sh" || exit 1
rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude '*.csproj' --exclude '*.slnx' --exclude /NuGet.config --exclude /global.json "$R/game/" "$D/"
EDITORS="${EDITORS:-6}" PROJ="$D" LOG="$R/build/logs/dev.log" XVFB_NUM=142 "$R/tools/unity.sh" Dev.Run 7>&- > "$R/build/logs/dev.last"; X=$?; echo $FROM > "$R/build/twin/.dev.from"; echo $X > "$R/build/twin/.dev.exit"; [ $X = 0 ] && rsync -a --ignore-existing --exclude "*.csproj" "$D/Assets/" "$R/game/Assets/";   # .meta files and what Setup made belong to the project
 tail -${MAX:-40} "$R/build/logs/dev.last"; exit $X
