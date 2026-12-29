"""Water and noise sheets for Bail Out the Sea, all computed, all tileable except the two sprites:  python models/surfaces_water.py [names]
Noise 512 RGBA (fbm low, fbm high, worley, ridged) · WaterN 1024 (RG normal, B height, A breaking crests) · Foam 512 (R lace, G bubbles, B soft, A = R)
Caustic 1024 grey (rays bent by a wavy surface and counted on the sea floor) · Drop 256 (RG normal, B thickness, A alpha) · Spray 1024, 4 x 4 frames (RGB light, A alpha)"""
import sys, os, numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates, gaussian_filter
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = f'{R}/game/Assets/Art'
def save(name, *ch):
    a = np.dstack([np.clip(c, 0, 1) for c in ch]); a = (a * 255 + .5).astype('u1'); im = Image.fromarray(a[..., 0] if a.shape[2] == 1 else a); os.makedirs(f'{R}/build/surfaces', exist_ok=True); im.save(f'{R}/build/surfaces/{name}.png'); os.replace(f'{R}/build/surfaces/{name}.png', f'{OUT}/{name}.png'); print(name, a.shape, 'means', [round(float(c.mean()), 3) for c in ch])
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def grid(n): g = (np.arange(n) + .5) / n; return np.meshgrid(g, 1 - g)   # v runs up
def perlin(u, v, p, seed):
    r = np.random.default_rng(seed); a = r.random((p, p)) * 6.28318; gx, gy = np.cos(a), np.sin(a); x = (u % 1) * p; y = (v % 1) * p; i = x.astype(int); j = y.astype(int); x -= i; y -= j; i %= p; j %= p; I = (i + 1) % p; J = (j + 1) % p
    s = x * x * x * (x * (x * 6 - 15) + 10); t = y * y * y * (y * (y * 6 - 15) + 10); d = lambda a, b, dx, dy: gx[b, a] * dx + gy[b, a] * dy
    A = d(i, j, x, y); B = d(I, j, x - 1, y); C = d(i, J, x, y - 1); D = d(I, J, x - 1, y - 1); return ((A + (B - A) * s) * (1 - t) + (C + (D - C) * s) * t) * 1.5
def fbm(u, v, p, o, seed, ridge=False):
    s = 0; a = 1
    for k in range(o): n = perlin(u, v, p << k, seed + k); s = s + a * ((1 - np.abs(n) * 2) if ridge else n); a *= .5
    return s
def cells(u, v, p, seed, jit=1.):
    r = np.random.default_rng(seed); px, py, w = r.random((p, p)), r.random((p, p)), r.random((p, p)); x = (u % 1) * p; y = (v % 1) * p; i = x.astype(int); j = y.astype(int); f = np.full(u.shape, 9.); g = f.copy(); who = np.zeros(u.shape)
    for b in range(-2, 3):
        for a in range(-2, 3):
            I = (i + a) % p; J = (j + b) % p; d = np.hypot(i + a + .5 + (px[J, I] - .5) * jit - x, j + b + .5 + (py[J, I] - .5) * jit - y); n = d < f; g = np.where(n, f, np.minimum(g, d)); f = np.where(n, d, f); who = np.where(n, w[J, I], who)
    return f, g, who
def level(x, lo=.5, hi=99.5): a, b = np.percentile(x, (lo, hi)); return np.clip((x - a) / (b - a), 0, 1)

def noise():
    u, v = grid(512); save('Noise', level(fbm(u, v, 4, 5, 1)), level(fbm(u, v, 24, 4, 20)), level(cells(u, v, 9, 40)[0], 0, 99.8), level(fbm(u, v, 5, 5, 60, True)))

def sea(n, seed, bands):
    """A periodic sea: each band is (waves per tile low, high, falloff, wind angle, how narrow, height). Gives height, slopes and sideways drift."""
    r = np.random.default_rng(seed); k = np.fft.fftfreq(n, 1 / n); kx, ky = np.meshgrid(k, k); K = np.hypot(kx, ky); K[0, 0] = 1; th = np.arctan2(ky, kx); S = np.zeros((n, n), complex)
    for lo, hi, fall, ang, nar, amp in bands:
        A = np.where((K >= lo) & (K <= hi), K ** -fall, 0) * (np.maximum(np.cos(th - ang), 0) ** nar + .03); A /= np.sqrt((A * A).sum()); S += amp * A * (r.normal(size=K.shape) + 1j * r.normal(size=K.shape))
    f = lambda s: np.fft.ifft2(s).real * n * n; w = 6.283185j; return f(S), f(S * w * kx), f(S * w * ky), f(1j * S * kx / K), f(1j * S * ky / K)
def water():
    n = 1024; h, _, _, dx, dy = sea(n, 5, [(3, 26, 1.7, .55, 2.5, .0050), (5, 40, 1.8, -.65, 4, .0024), (34, 130, 1.6, .9, 1.2, .00026), (110, 300, 1.2, .1, 1, .00004)])
    y, x = np.mgrid[0:n, 0:n].astype(float); c = 1.15 * n; px, py = x, y   # crests drawn together: solve where each point came from
    for _ in range(6): sx = map_coordinates(dx, (py, px), order=1, mode='grid-wrap') * c; sy = map_coordinates(dy, (py, px), order=1, mode='grid-wrap') * c; px = .5 * px + .5 * (x - sx); py = .5 * py + .5 * (y - sy)
    h = map_coordinates(h, (py, px), order=3, mode='grid-wrap'); d = lambda a, s: (np.roll(a, -1, s) - np.roll(a, 1, s)) * n / 2
    gx = d(h, 1); gy = -d(h, 0); jac = 1 + d(px - x, 1) / n * 0 + (np.roll(px, -1, 1) - np.roll(px, 1, 1)) % n / 2 - 1; z = 1 / np.sqrt(1 + gx * gx + gy * gy); print('slope rms', float(np.sqrt((gx ** 2 + gy ** 2).mean())))
    save('WaterN', .5 - .5 * gx * z, .5 - .5 * gy * z, level(h, .05, 99.95), smooth(1.25, 2.2, gaussian_filter(jac, 1.2, mode='wrap')) * smooth(.55, .85, level(h)))

def foam():
    u, v = grid(512); wu = u + .035 * fbm(u, v, 4, 4, 3); wv = v + .035 * fbm(u, v, 4, 4, 9); den = level(fbm(u, v, 3, 4, 90)); lace = np.zeros_like(u)
    for p, s, wid, k in ((6, 1, .34, 1.), (12, 2, .36, .84), (24, 3, .42, .46), (47, 4, .5, .24)):
        f, g, who = cells(wu + .3 * fbm(u, v, p, 2, 50 + p) / p, wv + .3 * fbm(u, v, p, 2, 70 + p) / p, p, s); e = (g - f); t = wid * (.35 + .9 * den); lace = np.maximum(lace, k * np.clip(1 - e / t, 0, 1) ** 1.25 * (.55 + .45 * who + .25 * den))
    f, g, who = cells(wu, wv, 64, 8); bub = smooth(.42, .30, f) * (.35 + .65 * smooth(.10, .32, f)) * (who > .35); fine = level(fbm(u, v, 40, 3, 11)); lace = np.clip(lace * (.82 + .3 * fine) + .22 * bub * np.clip(lace * 2.4, 0, 1), 0, 1); lace = level(lace, 0, 99.7)
    save('Foam', lace, bub * (.4 + .6 * den), level(gaussian_filter(lace, 9, mode='wrap'), .2, 99.8), lace)

def caustic():
    n, m = 1024, 3072; _, gx, gy, _, _ = sea(m, 21, [(3, 8, .6, .5, .3, .0024), (4, 11, .9, 2.4, .3, .0020), (9, 20, 1.6, -1.0, .3, .00022)])
    y, x = np.mgrid[0:m, 0:m] + .5; z = 1 / np.sqrt(1 + gx * gx + gy * gy); eta = 1 / 1.333; ci = z; k = eta * ci - np.sqrt(1 - eta * eta * (1 - ci * ci)); tx = -k * gx * z * -1; ty = -k * gy * z * -1; tz = -eta + k * z   # Snell
    div = (np.roll(gx, -1, 1) - np.roll(gx, 1, 1) + np.roll(gy, -1, 0) - np.roll(gy, 1, 0)) * m / 2; dep = .78 / (.25 * float(np.sqrt((div * div).mean()))); X = ((x / m - tx / tz * dep * 1) % 1) * n - .5; Y = ((y / m - ty / tz * dep) % 1) * n - .5; i = np.floor(X).astype(int); j = np.floor(Y).astype(int); a = X - i; b = Y - j; out = np.zeros(n * n)
    for di, dj, w in ((0, 0, (1 - a) * (1 - b)), (1, 0, a * (1 - b)), (0, 1, (1 - a) * b), (1, 1, a * b)): out += np.bincount((((j + dj) % n) * n + (i + di) % n).ravel(), w.ravel(), n * n)
    I = out.reshape(n, n) / (m / n) ** 2; I = .75 * gaussian_filter(I, .55, mode='wrap') + .25 * gaussian_filter(I, 5, mode='wrap'); print('light max', float(I.max()), 'median', float(np.median(I))); save('Caustic', 1 - np.exp(-.42 * np.maximum(I - .18, 0) ** 1.15))

def drop():
    n = 256; x, y = np.meshgrid(np.linspace(-1, 1, n), np.linspace(1, -1, n)); t = np.arctan2(y, x); r = np.hypot(x, y) / (.86 * (1 + .035 * np.sin(2 * t + .6) + .022 * np.sin(3 * t + 2) + .012 * np.sin(5 * t))); h = np.sqrt(np.clip(1 - r ** 2.3, 0, 1)); h = gaussian_filter(h, 2.0) + .03 * np.sin(5 * x + 3 * y) * np.clip(1 - r, 0, 1)
    gx = np.gradient(h, axis=1) * n / 2; gy = -np.gradient(h, axis=0) * n / 2; z = 1 / np.sqrt(1 + gx * gx + gy * gy); a = smooth(1.0, .90, r); save('Drop', .5 - .5 * gx * z, .5 - .5 * gy * z, h, a)

def spray():
    q, F = 256, 2; n = q * F; sheet = np.zeros((q * 4, q * 4)); light = np.zeros_like(sheet); r = np.random.default_rng(12); N = 1100; jets = 19; ja = (np.arange(jets) + r.uniform(-.35, .35, jets)) / jets * 6.283; js = r.uniform(.72, 1.22, jets); who = r.integers(0, jets, N); lead = r.random(N) ** .7
    ang = ja[who] + r.normal(0, .10, N); out = js[who] * (.30 + .62 * lead) * r.uniform(.85, 1.1, N); vx = np.cos(ang) * out * .92; up = js[who] * (.65 + 1.25 * lead) * r.uniform(.9, 1.08, N); dep = np.sin(ang) * out * .2; size = .019 * r.uniform(.25, 1, N) ** 3 * (1.3 - .7 * lead) + .0026; die = r.uniform(.62, 1.15, N)
    for f in range(16):
        t = (f + .6) / 16; al = np.zeros((n, n)); G = 2.6; X = .5 + vx * t * .78; Y = .10 + (up * t - .5 * G * t * t) * .92 + dep * t * .5; VX = vx * .78; VY = (up - G * t) * .92
        def stamp(cx, cy, sx, sy, dirx, diry, k):
            R_ = int(max(sx, sy) * n * 1.5) + 2; x0, y0 = int(cx * n), int((1 - cy) * n); a, b, c, d = max(x0 - R_, 0), min(x0 + R_ + 1, n), max(y0 - R_, 0), min(y0 + R_ + 1, n)
            if a >= b or c >= d: return
            xx, yy = np.meshgrid((np.arange(a, b) + .5) / n - cx, 1 - (np.arange(c, d) + .5) / n - cy); p = (xx * dirx + yy * diry) / sx; o = (-xx * diry + yy * dirx) / sy; al[c:d, a:b] = 1 - (1 - al[c:d, a:b]) * (1 - k * smooth(1.25, .55, np.hypot(p, o)))
        for i in range(N):
            if t > die[i] or Y[i] < .02: continue
            sp = np.hypot(VX[i], VY[i]) + 1e-6; s = size[i] * (1.1 - .55 * t / die[i]) * min(1, .5 + 4 * t); st = 1 + 1.7 * sp * (1 - t); stamp(X[i], Y[i], s * st, s / st ** .35, VX[i] / sp, VY[i] / sp, min(1, (die[i] - t) * 6))
        for j in range(jets):   # the thin sheet and the strands that the drops pinch off from
            if t < .55:
                for k in np.linspace(0, .9, 30): o = js[j] * (.30 + .62 * k); u_ = js[j] * (.65 + 1.25 * k); a_ = ja[j] + .05 * np.sin(9 * k + j); w = .021 * (1 - k * .85) * (1 - t / .55) ** .8 + .002; vx_, vy_ = np.cos(a_) * o * .72, (u_ - G * t) * .92; sp = np.hypot(vx_, vy_) + 1e-6; stamp(.5 + vx_ * t, .10 + (u_ * t - .5 * G * t * t) * .92 + np.sin(a_) * o * .1 * t, w * 1.7, w, vx_ / sp, vy_ / sp, .85 * (1 - t / .6))
        mist = gaussian_filter(al, 9 * F) * .34 * (1 - t); crown = np.clip(al, 0, 1); g = gaussian_filter(crown, F); sh = np.clip(.80 + 5.0 * (np.roll(g, 2, 0) - np.roll(g, -2, 0)) * -.35 + 0.12 * crown, .55, 1); a = np.clip(np.maximum(crown, mist), 0, 1); e = np.minimum.reduce(np.meshgrid(*[np.minimum(np.arange(n), n - 1 - np.arange(n))] * 2)); a = a * smooth(0, 8 * F, e)
        red = lambda z: z.reshape(q, F, q, F).mean((1, 3)); yy, xx = f // 4 * q, f % 4 * q; sheet[yy:yy + q, xx:xx + q] = red(a); light[yy:yy + q, xx:xx + q] = red(sh)
    save('Spray', light, np.clip(light * 1.02 + .01, 0, 1), np.clip(light * 1.04 + .03, 0, 1), sheet)

if __name__ == '__main__':
    todo = dict(Noise=noise, Drop=drop, Foam=foam, WaterN=water, Spray=spray, Caustic=caustic); os.makedirs(OUT, exist_ok=True)
    for n in sys.argv[1:] or todo: todo[n]()
