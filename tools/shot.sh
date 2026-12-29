#!/bin/bash
# Pictures of the real game from the newest test player:  tools/shot.sh "at 0; wait 3; shot town"   -> build/play/town.png   (same options as tools/play.sh; commands: game/Assets/Scripts/Dev/Driver.cs)
# The player is build/dev/Bail.x86_64. Rebuild it with tools/dev.sh (one build at a time, the lock waits for you).
exec "$(dirname "$0")/play.sh" "$@"
