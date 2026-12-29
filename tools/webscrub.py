#!/usr/bin/env python3
"""Takes this computer's home folder out of a packed web build:  tools/webscrub.py <folder with index.html and Build/>
The engine's own error texts carry the path it was compiled from. Same length, so nothing in the program moves; the piece gets a new name because names follow contents."""
import gzip, hashlib, os, re, sys
root = sys.argv[1]; home = os.path.expanduser('~').encode(); mask = (b'/' + b'x' * len(home))[:len(home)]; page = os.path.join(root, 'index.html'); html = open(page, encoding='utf-8').read(); n = 0
for f in sorted(os.listdir(os.path.join(root, 'Build'))):
    p = os.path.join(root, 'Build', f); b = open(p, 'rb').read(); packed = f.endswith('.gzp'); raw = gzip.decompress(b) if packed else b
    if home not in raw: continue
    raw = raw.replace(home, mask); n += 1
    if not packed: open(p, 'wb').write(raw); continue
    new = gzip.compress(raw, 9, mtime=0); name = hashlib.sha256(new).hexdigest()[:16] + '.gzp'; old = '["%s",%d,' % (f, len(b))
    if old not in html: sys.exit('webscrub: %s is not in the page as expected' % f)
    html = html.replace(old, '["%s",%d,' % (name, len(new))); open(os.path.join(root, 'Build', name), 'wb').write(new); os.remove(p)
open(page, 'w', encoding='utf-8').write(html); print('webscrub: %d files cleaned' % n)
