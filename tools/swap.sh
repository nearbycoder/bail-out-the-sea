#!/bin/bash
# New C# in the test player without Unity, in about 10 s:   tools/swap.sh <folder>    then   PLAYER=<folder>/Bail.x86_64 tools/shot.sh "..."
# Copies the newest test player (build/ram/dev) to the folder and compiles only the scripts anew against it. Scripts only: shaders, models, scenes, settings and new Resources need tools/dev.sh. The scripts must not use engine parts that the last build left out.
R="$(cd "$(dirname "$0")/.." && pwd)"; TO="$(realpath -m "${1:?folder for the new player}")"; FROM="${FROM:-$R/build/ram/dev}"; [ -d "$FROM/Bail_Data/Managed" ] || { echo "no player to start from: tools/dev.sh"; exit 1; }
V=$(awk '/m_EditorVersion:/{print $2}' "$R/game/ProjectSettings/ProjectVersion.txt"); D="$HOME/Unity/Hub/Editor/$V/Editor/Data"; O=$(mktemp -d); mkdir -p "$TO"; [ "$(realpath "$FROM")" = "$TO" ] || rsync -a --delete "$FROM/" "$TO/"; M="$TO/Bail_Data/Managed"
make() {   # name, folders...
  local n="$1"; shift; { echo "-nologo -target:library -optimize+ -debug:portable -langversion:latest -unsafe+ -nullable:disable -nowarn:0649,0169,0414,0108,0618,8632,1701,1702,0436 -nostdlib+ -out:$O/$n.dll -define:UNITY_7000_0_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_LINUX;ENABLE_INPUT_SYSTEM;UNITY_URP;ENABLE_CORECLR"
    for f in "$M"/*.dll; do case "$(basename "$f")" in "$n.dll"|Main.EntryPoint.dll) ;; *) echo "-r:\"$f\"";; esac; done; find "$@" -name '*.cs' -not -path '*/Editor/*' -printf '"%p"\n'; } > "$O/$n.rsp"
  "$D/DotNetSdk/dotnet" "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll -noconfig @"$O/$n.rsp" 2>&1 | grep -E "error" | sed "s#$R/##" | sort -u | head -20; [ -f "$O/$n.dll" ]; }
A="$R/game/Assets"; make Rules "$A/Scripts/Rules" && cp --remove-destination "$O/Rules.dll" "$M/" && mkdir "$O/s" && for f in $(cd "$A" && find . -name '*.cs' -not -path '*/Editor/*' -not -path './Scripts/Rules/*'); do echo "$A/$f"; done > "$O/list" && make Assembly-CSharp $(cat "$O/list") && cp --remove-destination "$O/Assembly-CSharp.dll" "$M/"; X=$?
rm -rf "$O"; [ $X = 0 ] && echo "swapped: $TO/Bail.x86_64" || echo "swap: the old scripts stay"; exit $X
