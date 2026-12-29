"""Packs the baked layers (build/surfaces/N.raw) into Art/Surface.png and Art/Bump.png:  python models/surfaces.py [layers]
Five columns, four rows, layer 0 top left, 1024 a cell. Normal and occlusion are worked out from the same height, so all maps agree.
Surface: RGB = linear colour / mean colour * 0.214 as sRGB (0.5 grey is exactly the tint), A = 0.5 + roughness change.
Bump: RG = normal (+Y up), B = occlusion, A = height 0..1.
SurfaceSmall and BumpSmall are the same sheets at 512 a cell for the web and Android builds:  python models/surfaces.py small   makes only those, from the big ones."""
import sys, os, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); IN = os.environ.get('SURFACES', f'{R}/build/surfaces'); OUT = f'{R}/game/Assets/Art'; N = 1024
NAMES = 'plain planks painted_wood brick ashlar plaster slate terracotta iron rust brass cobble sand rock silt grass canvas bark barnacle hide'.split()
#        metres a tile covers, and how much the relief is overstated so that it still reads from the camera
SIZE = [1.0, 1.2, 1.2, 1.6, 2.4, 2.5, 1.6, 1.6, 1.0, 1.2, 0.8, 1.5, 2.0, 4.0, 3.0, 1.0, 0.8, 1.0, 0.6, 2.0]
PUSH = [1.4, 1.7, 2.0, 1.6, 1.5, 1.6, 1.3, 1.0, 1.8, 1.8, 2.4, 1.0, 1.3, 1.1, 1.2, 0.8, 1.3, 1.1, 0.8, 1.5]

def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)
def linear(x): return np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
def roll(h, dx, dy): return np.roll(h, (-dy, -dx), (0, 1))
def occlusion(h, step):
    """How much sky each texel sees: the horizon in eight directions, near and far."""
    o = np.zeros_like(h)
    for ax, ay in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
        t = np.zeros_like(h); l = (ax * ax + ay * ay) ** .5
        for d in (1, 2, 4, 8, 14, 24): np.maximum(t, (roll(h, ax * d, ay * d) - h) / (step * d * l) * (1 - d / 40), out=t)
        o += 1 - t / np.sqrt(1 + t * t)
    return o / 8

def layer(i):
    a = np.fromfile(f'{IN}/{i}.raw', '<f4').reshape(N, N, 5); c = np.maximum(a[..., :3], 0); h = a[..., 3] * PUSH[i]; q = a[..., 4]; step = SIZE[i] / N
    rgb = srgb(c / c.mean((0, 1)) * .21404); rough = np.clip(.5 + (q - q.mean()), 0, 1)
    gx = (roll(h, 1, 0) - roll(h, -1, 0)) / (2 * step); gy = (roll(h, 0, -1) - roll(h, 0, 1)) / (2 * step)
    k = 1 / np.sqrt(1 + (gx * gx + gy * gy) / 9); gx *= k; gy *= k; z = 1 / np.sqrt(1 + gx * gx + gy * gy)
    lo, hi = np.percentile(h, (.2, 99.8)); ao = occlusion(h, step)
    few = lambda a, n: np.round(a * n) / n   # fewer steps than a byte has: slightly smaller files
    s = np.dstack([rgb, few(rough, 63)]); b = np.dstack([.5 - .5 * gx * z, .5 - .5 * gy * z, few(ao, 63), few(np.clip((h - lo) / (hi - lo), 0, 1), 127)])
    return i, (s * 255 + .5).astype('u1'), (b * 255 + .5).astype('u1'), (hi - lo) / PUSH[i]

def half(a):
    """The mean of every 2 x 2 texels (even cells, so nothing leaks from one layer into the next)."""
    return (a[0::2, 0::2] + a[1::2, 0::2] + a[0::2, 1::2] + a[1::2, 1::2]) / 4

def small(job):
    """One layer at half size. Colour is averaged as light, normals as directions, so both keep their mean."""
    f, a = job; x = a.astype('f4') / 255
    if f == 'Surface': o = np.dstack([srgb(half(linear(x[..., :3]))), half(x[..., 3:])])
    else:
        n = x[..., :2] * 2 - 1; n = half(np.dstack([n, np.sqrt(np.maximum(0, 1 - (n * n).sum(-1)))])); n /= np.sqrt((n * n).sum(-1, keepdims=True))
        o = np.dstack([n[..., :2] * .5 + .5, half(x[..., 2:])])
    return (np.clip(o, 0, 1) * 255 + .5).astype('u1')

def save(job):
    """Writes beside the old picture and swaps, so that nobody ever reads half a file."""
    f, a = job; t = f'{OUT}/.{f}.tmp'; Image.fromarray(a).save(t, 'PNG', compress_level=6); os.replace(t, f'{OUT}/{f}.png'); return f, a.shape, os.path.getsize(f'{OUT}/{f}.png') / 1e6

if __name__ == '__main__':
    only = sys.argv[1:] == ['small']; want = [] if only else [int(x) for x in sys.argv[1:]] or list(range(20)); os.makedirs(OUT, exist_ok=True); F = ('Surface', 'Bump'); sheets = []
    for f in F:
        p = f'{IN}/{f}.npy'; sheets.append(np.array(Image.open(f'{OUT}/{f}.png')) if only else np.load(p) if os.path.exists(p) else np.full((4 * N, 5 * N, 4), (128, 128, 255 if f == 'Bump' else 128, 128), 'u1'))
    at = lambda i, n: np.s_[i // 5 * n:i // 5 * n + n, i % 5 * n:i % 5 * n + n]; H = N // 2
    with ProcessPoolExecutor(int(os.environ.get('JOBS', 6))) as ex:
        for i, s, b, span in ex.map(layer, want): sheets[0][at(i, N)] = s; sheets[1][at(i, N)] = b; print(f'{i:2} {NAMES[i]:13} tile {SIZE[i]} m, relief {span * 1000:.1f} mm')
        out = [] if only else list(zip(F, sheets))
        for f, a in zip(F, sheets):
            q = np.empty((4 * H, 5 * H, 4), 'u1')
            for i, c in enumerate(ex.map(small, ((f, a[at(i, N)]) for i in range(20)))): q[at(i, H)] = c
            out.append((f + 'Small', q))
            if not only: np.save(f'{IN}/{f}.npy', a)
        for f, d, mb in ex.map(save, out): print(f'{f}.png {d[1]} x {d[0]}, {mb:.1f} MB')
