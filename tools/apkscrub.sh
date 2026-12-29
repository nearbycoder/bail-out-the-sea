#!/bin/bash
# Takes this computer's home folder out of an APK and signs it again with the game's own key:   tools/apkscrub.sh <apk> <slug>
# The path is replaced at the same length, so no code moves. The password is read from its file and never shown.
set -euo pipefail; A="$(realpath "$1")"; K="$HOME/idle8/keys/$2"; V=$(awk '/m_EditorVersion:/{print $2}' "$(dirname "$0")/../game/ProjectSettings/ProjectVersion.txt"); P="$HOME/Unity/Hub/Editor/$V/Editor/Data/PlaybackEngines/AndroidPlayer"; export JAVA_HOME="$P/OpenJDK" PATH="$P/OpenJDK/bin:$PATH"; B=$(ls -d "$P"/SDK/build-tools/* | sort -V | tail -1)
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
python3 - "$A" "$T/a.apk" "$HOME" <<'P'
import sys,zipfile
h=sys.argv[3].encode(); m=(b'/'+b'x'*len(h))[:len(h)]; n=0
with zipfile.ZipFile(sys.argv[1]) as i, zipfile.ZipFile(sys.argv[2],'w') as o:
    for e in i.infolist():
        if e.filename.startswith('META-INF/') and e.filename.rsplit('.',1)[-1] in ('SF','RSA','EC','MF'): continue
        b=i.read(e); n+=h in b; b=b.replace(h,m); x=zipfile.ZipInfo(e.filename,e.date_time); x.compress_type=e.compress_type; x.external_attr=e.external_attr; o.writestr(x,b,compresslevel=9)
print('apkscrub: %d files cleaned'%n)
P
"$B/zipalign" -f -P 16 4 "$T/a.apk" "$T/b.apk"; ALIAS=$(keytool -list -keystore "$K/release.keystore" -storepass:file "$K/release.pass" 2>/dev/null | sed -nE 's/^([^,]+),.*PrivateKeyEntry.*/\1/p' | head -1)
printf '%s\n%s\n' "$(cat "$K/release.pass")" "$(cat "$K/release.pass")" > "$T/p"; "$B/apksigner" sign --ks "$K/release.keystore" --ks-key-alias "$ALIAS" --ks-pass "file:$T/p" --key-pass "file:$T/p" --out "$T/c.apk" "$T/b.apk"; mv "$T/c.apk" "$A"; echo "signed again"
