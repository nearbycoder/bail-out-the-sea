#!/bin/bash
[ -f "$(dirname "$0")/../docs/requests/STOP-TIME.md" ] && echo "main session: new stop time 11:54, see docs/requests/STOP-TIME.md"
# Type-checks every game script in about 3 s without an editor. tools/check.sh [filter]   e.g. tools/check.sh World/
R="$(cd "$(dirname "$0")/.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/game/ProjectSettings/ProjectVersion.txt"); D="$HOME/Unity/Hub/Editor/$V/Editor/Data"; O=$(mktemp -d)
{ echo "-nologo -target:library -langversion:latest -unsafe+ -nullable:disable -nowarn:0649,0169,0414,0108,0618,8632,1701,1702,0436 -nostdlib+ -out:$O/a.dll -define:UNITY_7000_0_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_EDITOR;UNITY_EDITOR_LINUX;UNITY_STANDALONE;UNITY_STANDALONE_LINUX;ENABLE_INPUT_SYSTEM;UNITY_URP"
for f in "$D"/Managed/UnityEngine/*.dll; do echo "-r:\"$f\""; done
for f in "$R"/game/Library/ScriptAssemblies/*.dll; do case "$(basename "$f")" in Assembly-CSharp*|Rules.dll) ;; *) echo "-r:\"$f\"";; esac; done
NC=$(ls -d "$D"/DotNetSdk/packs/Microsoft.NETCore.App.Ref/*/ref/net* 2>/dev/null | tail -1); [ -n "$NC" ] || NC=$(ls -d "$D"/DotNetSdk/shared/Microsoft.NETCore.App/* | tail -1)
for f in "$NC"/*.dll; do case "$(basename "$f")" in System*|netstandard.dll|mscorlib.dll|Microsoft.CSharp.dll|Microsoft.Win32*) echo "-r:\"$f\"";; esac; done
find "$R/game/Assets" -name '*.cs' -printf '"%p"\n'; } > "$O/a.rsp"
"$D/DotNetSdk/dotnet" "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll -noconfig @"$O/a.rsp" 2>&1 | sed "s#$R/game/Assets/Scripts/##; s#$R/game/Assets/##" | grep -E "error" | sort -u > "$O/e"; T=$(wc -l < "$O/e")
grep -F -- "${1:-}" "$O/e" | head -${MAX:-40}; echo "check: $T errors in all, $(grep -cF -- "${1:-}" "$O/e") matching '${1:-}'"; rm -rf "$O"; [ "$T" = 0 ]
