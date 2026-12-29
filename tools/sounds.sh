#!/bin/bash
# Does every sound the code asks for exist, is every sound used, does every loop and every piece of music have its files, and does anything clip?   tools/sounds.sh [peaks]
cd "$(dirname "$0")/.." && python3 - "$@" <<'E'
import re, sys, glob, os, json, subprocess
A = 'game/Assets/Resources/Audio/'; src = {f: open(f, encoding='utf8').read() for f in glob.glob('game/Assets/Scripts/**/*.cs', recursive=True)}
have = {}; [have.setdefault(re.sub(r'_\d+$', '', os.path.basename(f)[:-4]), []).append(f) for f in glob.glob(A + 'Fx/*.ogg')]
snd = src['game/Assets/Scripts/Audio/Sound.cs']; body = snd[snd.index('static string Alias'):]; body = body[:body.index('};')]; alias = {}
for left, right in re.findall(r'((?:"\w+"(?: or )?)+) => "(\w+)"', body): [alias.__setitem__(w, right) for w in re.findall(r'"(\w+)"', left)]
own = set(re.findall(r'case "(\w+)": (?:At|Play|Air|Pull)', snd)); used = {}; bad = 0
for f, t in src.items():
    sound = f.endswith('Sound.cs') or f.endswith('Ambience.cs')
    for m in re.finditer(r'(?:Sfx\??\.Invoke|Ui\??\.Invoke|Sound\.(?:Play|At)' + (r'|\bsnd\.At|\bPlay|\bAt' if sound else '') + r')\(((?:[^()"]|"\w*"|\([^()]*\))*)', t):
        for w in re.findall(r'"([a-z_0-9]+)"', m[1]): used.setdefault(w, set()).add(os.path.basename(f))
if 'string n =' in snd: [used.setdefault(w, set()).add('Sound.cs') for w in re.findall(r'[?:] "([a-z_]+)"', snd)]
for w in sorted(used):
    n = w if w in have else re.sub(r'_\d$', '', w); n = n if n in have else alias.get(w, w)
    if n not in have and w not in own: print('MISSING', w, 'asked for in', ', '.join(sorted(used[w]))); bad = 1
reach = {re.sub(r'_\d$', '', w) for w in used} | {alias.get(w, w) for w in used}; print('never played:', ' '.join(sorted(set(have) - reach)) or 'none')
for w in re.findall(r'= L\("(\w+)"\)', src['game/Assets/Scripts/Audio/Ambience.cs']):
    if not os.path.exists(A + f'Loops/loop_{w}.ogg'): print('MISSING loop', w); bad = 1
for p in json.load(open(A + 'Music/pieces.json'))['pieces']:
    for i in range(p['stems']):
        if not os.path.exists(A + f"Music/{p['name']}_{'abc'[i]}.ogg"): print('MISSING music', p['name'], i); bad = 1
if 'peaks' in sys.argv:
    for f in sorted(glob.glob(A + '*/*.ogg')):
        r = subprocess.run(['ffmpeg', '-nostats', '-hide_banner', '-i', f, '-af', 'volumedetect', '-f', 'null', '-'], capture_output=True, text=True).stderr; p = float(re.search(r'max_volume: (\S+)', r)[1])
        if p > -1: print('LOUD', os.path.basename(f), p, 'dB'); bad = 1
print(f'sounds: {len(used)} names asked for, {len(have)} sounds in {sum(map(len, have.values()))} files,', 'FAULTS' if bad else 'all there'); sys.exit(bad)
E
