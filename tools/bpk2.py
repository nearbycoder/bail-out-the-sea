"""Turns packed models of the first format (BPK1) into BPK2 without baking the shade again:  python tools/bpk2.py game/Assets/Resources/Models/*.bytes"""
import numpy as np, struct, sys, os
def zz(d, bits):
    m = (1 << bits) - 1; d = d & m; neg = d >= (1 << (bits - 1)); return np.where(neg, (((1 << bits) - d) * 2 - 1), d * 2) & m
def conv(b):
    i = 4; nn, = struct.unpack_from('<i', b, i); o = bytearray(b'BPK2' + b[4:36]); i = 36
    for _ in range(nn):
        l, = struct.unpack_from('<i', b, i); o += b[i:i + 4 + l + 36]; size = struct.unpack_from('<3f', b, i + 4 + l + 24); i += 4 + l + 36; nv, ni, w = struct.unpack_from('<3i', b, i); i += 12
        v = np.frombuffer(b, 'u1', nv * 18, i).reshape(nv, 18); i += nv * 18; x = np.frombuffer(b, '<u2' if w == 2 else '<u4', ni, i).astype('i8'); i = (i + ni * w + 3) & ~3
        cell = max(max(size) / 8192, .0004); grid = [min(65535, max(1, int(s / cell + .5))) for s in size]; o += struct.pack('<5i', nv, ni, *grid)
        first = np.full(nv, 1 << 40); np.minimum.at(first, x, np.arange(ni)); q = np.argsort(first, kind='stable'); inv = np.empty(nv, 'i8'); inv[q] = np.arange(nv); v = v[q]; x = inv[x]
        p = v[:, :10].copy().view('<u2').reshape(nv, 5).astype('i8')
        for a in range(3): p[:, a] = np.rint(p[:, a] / 65535 * grid[a]).astype('i8')
        n = np.where(p[:, 3:] > 32767, p[:, 3:] - 65536, p[:, 3:]); p[:, 3:] = np.rint(n / 32767 * 255).astype('i8')
        d = zz(np.diff(p, axis=0, prepend=np.zeros((1, 5), 'i8')), 16)
        for a in range(5): o += (d[:, a] & 255).astype('u1').tobytes() + (d[:, a] >> 8).astype('u1').tobytes()
        c = v[:, 10:].astype('i8'); d = zz(np.diff(c, axis=0, prepend=np.zeros((1, 8), 'i8')), 8)
        for a in range(8): o += d[:, a].astype('u1').tobytes()
        top = np.maximum.accumulate(np.concatenate([[-1], x[:-1]])) + 1; e = top - x
        for s in (0, 8, 16): o += ((e >> s) & 255).astype('u1').tobytes()
        while len(o) & 3: o.append(0)
        assert (e >= 0).all()
    return bytes(o)
k = a = z = 0
for f in sys.argv[1:]:
    b = open(f, 'rb').read()
    if b[:4] == b'BPK1': n = conv(b); open(f + '.new', 'wb').write(n); os.replace(f + '.new', f); k += 1; a += len(b); z += len(n)
    else: os.utime(f)
print('converted', k, a, z)
