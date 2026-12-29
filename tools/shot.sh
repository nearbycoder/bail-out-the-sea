#!/bin/bash
# Pictures of the real game from the newest test player:  tools/shot.sh "at 0; wait 3; shot town"   -> build/play/town.png   (same options as tools/play.sh; commands: game/Assets/Scripts/Dev/Driver.cs)
# Rebuild the player with tools/dev.sh after edits (one build at a time; whoever waits gets the shared result).
exec "$(dirname "$0")/play.sh" "$@"
