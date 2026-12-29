#!/bin/bash
# Plays the whole game without pictures: a careful, a sloppy and an idle player, then the rule tests. Under a minute. Exits non-zero if anything is wrong.
#   bot/run.sh                 players, tests, timeline of the careful player
#   bot/run.sh doc <file>      the same, and writes the full timeline to <file>
#   bot/run.sh who sloppy      only that player (careful, sloppy, idle) and the timeline
#   bot/run.sh tune 40 [costs] works out Sim.Lpm (and prices) for the target times; bot/apply.py puts them into the source
# Compiles with the editor's own compiler (no NuGet, no network). Bot.csproj builds the same thing with: dotnet build bot/Bot.csproj -p:BotFramework=net10.0
set -e; R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R"; V=$(awk '/m_EditorVersion:/{print $2}' game/ProjectSettings/ProjectVersion.txt); K="$HOME/Unity/Hub/Editor/$V/Editor/Data/DotNetSdk"; O="build/rules/${BOT_OUT:-fast}"; mkdir -p "$O"
NC=$(ls -d "$K"/shared/Microsoft.NETCore.App/* | tail -1); v=$(basename "$NC")
{ echo "-nologo -target:exe -optimize+ -langversion:latest -nullable:disable -nowarn:0649,0169,0414 -nostdlib+ -out:$O/Bot.dll"; for f in "$NC"/System*.dll "$NC"/mscorlib.dll "$NC"/netstandard.dll; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done; ls bot/*.cs game/Assets/Scripts/Rules/*.cs; } > "$O/bot.rsp"
echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$v\"},\"configProperties\":{\"System.Globalization.Invariant\":true}}}" > "$O/Bot.runtimeconfig.json"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_ROOT="$K"
"$K/dotnet" "$K"/sdk/*/Roslyn/bincore/csc.dll -noconfig @"$O/bot.rsp"
exec "$K/dotnet" "$O/Bot.dll" "$@"
