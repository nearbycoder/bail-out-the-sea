"""Instruments, room and mastering. Everything is made from sums of sines, noise and feedback: no samples."""
import numpy as np
from scipy import signal
from functools import lru_cache
SR = 44100
rng = np.random.default_rng(20261229)

def seed(n):
    global rng; rng = np.random.default_rng(n)
def T(d): return np.arange(int(d * SR)) / SR
def mtof(m): return 440.0 * 2 ** ((m - 69) / 12)
def bp(x, lo, hi, o=2): return signal.sosfilt(signal.butter(o, [lo, min(hi, SR * .49)], 'band', fs=SR, output='sos'), x, axis=0)
def lp(x, f, o=2): return signal.sosfilt(signal.butter(o, min(f, SR * .49), 'low', fs=SR, output='sos'), x, axis=0)
def hp(x, f, o=2): return signal.sosfilt(signal.butter(o, f, 'high', fs=SR, output='sos'), x, axis=0)
def peak(x, f, q, g):
    """Bell EQ, gain in dB."""
    A = 10 ** (g / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
    b = np.array([1 + al * A, -2 * c, 1 - al * A]); a = np.array([1 + al / A, -2 * c, 1 - al / A]); return signal.lfilter(b / a[0], a / a[0], x, axis=0)
def noise(n): return rng.standard_normal(int(n))
def smooth(n, hz, amt=1.0):
    """Slow random wander, about hz changes a second, unit size."""
    k = max(4, int(n / SR * hz) + 4); p = rng.standard_normal(k); x = np.linspace(0, k - 1.001, int(n)); i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f); return amt * (p[i] * (1 - f) + p[i + 1] * f)
def adsr(n, a, d, s, r, hold=None):
    """n samples in all; release starts at n - r."""
    n = int(n); a = max(1, int(a * SR)); d = max(1, int(d * SR)); r = max(1, int(r * SR)); e = np.full(n, float(s)); m = min(a, n); e[:m] = np.sin(np.linspace(0, np.pi / 2, m)) ** 1.5
    if n > a: k = min(d, n - a); e[a:a + k] = s + (1 - s) * np.exp(-np.linspace(0, 5, k))
    k = min(r, n); e[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2; return e
def fades(x, a=.002, b=.01):
    n = len(x); a = min(n // 2, max(1, int(a * SR))); b = min(n // 2, max(1, int(b * SR))); w = np.ones(n); w[:a] = np.linspace(0, 1, a); w[-b:] = np.linspace(1, 0, b) ** 1.5; return x * (w if x.ndim == 1 else w[:, None])

# ---------------------------------------------------------------- strings: a delay line with a filter in the loop
def pluck(f, dur, vel=.7, bright=.5, damp=.996, pos=.16, body='guitar', stiff=.0):
    per = SR / f; s = .22 - .17 * bright; N = int(per); b = per - N
    n = int(dur * SR); ex = noise(N + 2); ex = lp(ex, 1200 + 9000 * bright * (.4 + .6 * vel), 1); ex -= ex.mean()
    x = np.zeros(n); m = min(n, len(ex)); x[:m] = ex[:m]; k = max(1, int(per * pos)); y = x.copy(); y[k:] -= x[:-k]
    g = damp ** (110 / max(60, f)) if f < 110 else damp; loop = np.convolve([1 - b, b], [s, 1 - 2 * s, s])
    a = np.zeros(N + 4); a[0] = 1; i0 = N - 1; a[i0:i0 + 4] -= g * loop
    y = signal.lfilter([1], a, y)
    if body == 'guitar': y = y + .6 * bp(y, 85, 125, 1) + .8 * bp(y, 180, 240, 1) + .35 * bp(y, 380, 460, 1); y = hp(y, 70)
    elif body == 'mando': y = .7 * y + .9 * bp(y, 420, 620, 1) + .5 * bp(y, 1500, 2300, 1); y = hp(y, 180)
    elif body == 'bass': y = lp(y, 900, 1) + .4 * bp(y, 60, 110, 1)
    pk = np.abs(y).max() + 1e-9; return fades(y / pk * vel, .0008, min(.08, dur * .3))
def mandolin(f, dur, vel=.6, bright=.75):
    a = pluck(f * 2 ** (2.6 / 1200), dur, vel, bright, .9945, .11, 'mando'); b = pluck(f * 2 ** (-3 / 1200), dur, vel, bright, .9945, .14, 'mando'); d = int(.004 * SR); a[d:] += b[:-d]; return a * .7
def pizz(f, dur, vel=.7):
    y = pluck(f, min(dur, 1.1), vel, .28, .975, .22, 'guitar'); n = len(y); return y * np.exp(-np.arange(n) / SR * 3.2) * 1.3

# ---------------------------------------------------------------- struck bars: a few modes that die at their own speed
def modal(f, dur, ratios, amps, decays, vel=.7, click=.15, clickf=5000, spread=.0015):
    t = T(dur); y = np.zeros(len(t))
    for r, a, d in zip(ratios, amps, decays):
        fr = f * r * (1 + rng.uniform(-spread, spread))
        if fr > SR * .45: continue
        y += a * np.exp(-t / d) * np.sin(2 * np.pi * fr * t + rng.uniform(0, 1))
    k = int(.004 * SR); c = bp(noise(k * 6), clickf * .5, min(clickf * 1.8, 18000), 1) * np.exp(-np.arange(k * 6) / k); y[:min(len(y), len(c))] += click * c[:len(y)] * .5
    return fades(y * vel, .0004, dur * .25)
def glock(f, dur=2.2, vel=.5): return modal(f, dur, [1, 2.756, 5.404, 8.93], [1, .32 * vel + .08, .16 * vel, .05], [.75 * dur / 2.2 + .25, .28, .12, .05], vel, .12, 8000)
def marimba(f, dur=1.4, vel=.6): return modal(f, dur, [1, 3.93, 9.24], [1, .28 * vel, .1 * vel], [.42 * (260 / f) ** .4, .11, .035], vel, .1, 1800)
def kalimba(f, dur=1.8, vel=.5): return modal(f, dur, [1, 1.003, 5.9, 10.3], [.7, .5, .12 * vel, .04], [.7, .55, .07, .03], vel, .22, 2600)
def bell(f, dur=4, vel=.5): return modal(f, dur, [.5, 1, 1.183, 1.506, 2, 2.514, 2.662, 3.011, 4.166, 5.433], [.35, .7, .45, .25, .9, .18, .14, .22, .12, .07], [dur * .7, dur * .45, dur * .4, dur * .3, dur * .26, .5, .45, .35, .22, .14], vel * .5, .1, 4000)

# ---------------------------------------------------------------- blown and bowed: harmonics shaped by formants, with drift
def forms(fr, fs):
    g = np.zeros_like(fr, dtype=float)
    for f, w, a in fs: g += a / (1 + ((fr - f) / w) ** 2)
    return g
TAB = 8192
def table(a, ph):
    """One period holding harmonics 1.. with these sizes and phases."""
    X = np.zeros(TAB // 2 + 1, complex); X[1:len(a) + 1] = a * np.exp(1j * ph) * -1j * TAB / 2; y = np.fft.irfft(X); return np.append(y, y[0])
LEV = np.array([.05, .15, .3, .5, .75, 1.0])
def additive(phase, f, n, amps_fn, top=11000, env=None, bright_env=None):
    """Sum of harmonics of a common (wobbling) phase, read from a table of one period. bright_env 0..1 opens the upper ones."""
    K = max(1, int(min(top / f, 60))); k = np.arange(1, K + 1); a = np.asarray(amps_fn(k * f, k), float); ph = ((k - 1) * 1.7) % 6.28
    x = (phase / (2 * np.pi)) % 1 * TAB; i = np.minimum(x.astype(np.int64), TAB - 1); fr = x - i
    if bright_env is None: w = table(a, ph); return w[i] * (1 - fr) + w[i + 1] * fr
    W = np.array([table(a * b ** (np.minimum(k - 1, 14) * .28), ph) for b in LEV]); e = np.interp(bright_env, LEV, np.arange(len(LEV))); j = np.minimum(e.astype(np.int64), len(LEV) - 2); q = e - j
    lo = W[j, i] * (1 - fr) + W[j, i + 1] * fr; hi = W[j + 1, i] * (1 - fr) + W[j + 1, i + 1] * fr; return lo * (1 - q) + hi * q
BOX = [(420, 260, .5), (950, 350, 1.0), (1700, 420, .65), (2900, 700, .45), (4600, 900, .16)]
def reed(f, dur, vel=.6, cents=5, air=.012, soft=False):
    """Concertina: two free reeds a few cents apart in a wooden box, with bellows."""
    n = int(dur * SR); t = np.arange(n) / SR; bel = 1 + .07 * smooth(n, 1.3) + .035 * smooth(n, 5); scoop = -14 * np.exp(-t / .035); y = np.zeros(n)
    for c, g in ((-cents * .4, 1.0), (cents * .6, .8)):
        fr = f * 2 ** ((c + scoop + 1.6 * smooth(n, .9)) / 1200); ph = 2 * np.pi * np.cumsum(fr) / SR + rng.uniform(0, 6)
        y += g * additive(ph, f, n, lambda q, k: (1 / k ** (1.0 if soft else .72)) * (.25 + forms(q, BOX)) * np.where(k % 2 == 0, .72, 1), 9000 if soft else 12000)
    e = adsr(n, .045 if not soft else .16, .12, .84, .09 if not soft else .25) * bel; y = y * e; y += air * bp(noise(n), 1500, 6000, 1) * e
    c = int(.02 * SR); 
    if n > c: y[:c] += .05 * bp(noise(c), 900, 3500, 1) * np.linspace(1, 0, c)
    return y / 3.2 * vel
def tuba(f, dur, vel=.7):
    n = int(dur * SR); t = np.arange(n) / SR; cen = -25 * np.exp(-t / .03) + 2 * smooth(n, 1.5) + 5 * np.sin(2 * np.pi * 4.6 * t) * np.clip((t - .35) * 2, 0, 1); ph = 2 * np.pi * np.cumsum(f * 2 ** (cen / 1200)) / SR
    e = adsr(n, .035, .16, .66, .08); y = additive(ph, f, n, lambda q, k: np.exp(-(k - 1) * .27) * (.5 + forms(q, [(230, 130, 1.2), (520, 260, .5)])), 2600, bright_env=.35 + .65 * e * (.55 + .45 * vel)); y = y * e; y += .03 * bp(noise(n), 200, 900, 1) * np.exp(-t / .04); return y / 2.2 * vel
STR = [(280, 120, .9), (480, 160, .7), (900, 300, .5), (1500, 500, .35), (2700, 900, .3)]
def bowed(f, dur, vel=.6, a=.14, vib=5.2, depth=11, r=.25):
    n = int(dur * SR); t = np.arange(n) / SR; cen = depth * np.sin(2 * np.pi * (vib * t + .3 * np.sin(t * 1.3))) * np.clip((t - .15) * 2.2, 0, 1) + 2.5 * smooth(n, 3); ph = 2 * np.pi * np.cumsum(f * 2 ** (cen / 1200)) / SR
    e = adsr(n, a, .2, .85, r) * (1 + .06 * smooth(n, 4)); y = additive(ph, f, n, lambda q, k: k ** -.95 * (.3 + forms(q, STR)), 8000, bright_env=.5 + .5 * e); return (y * e + .02 * bp(noise(n), 1800, 6000, 1) * e) / 2.4 * vel
def glass(f, dur, vel=.5, a=.35, r=.9):
    """Bowed wine glass: nearly a sine, with a wet finger on the rim."""
    n = int(dur * SR); t = np.arange(n) / SR; ph = 2 * np.pi * np.cumsum(f * 2 ** ((1.5 * smooth(n, 1) - 10 * np.exp(-t / .12)) / 1200)) / SR; e = adsr(n, a, .3, .9, r); trem = 1 + .16 * np.sin(2 * np.pi * (3.1 + rng.uniform(-.5, .5)) * t + rng.uniform(0, 6))
    y = np.sin(ph) + .16 * np.sin(2.003 * ph) + .07 * np.sin(3.01 * ph) + .035 * np.sin(4.98 * ph); return (y * trem + .05 * bp(noise(n), f * 1.8, min(f * 2.4, 15000), 1)) * e * vel * .6
VOW = {'a': [(730, 110, 1), (1150, 130, .55), (2650, 220, .22), (3500, 300, .12)], 'o': [(430, 90, 1), (820, 110, .5), (2500, 220, .1), (3300, 300, .06)], 'u': [(330, 80, 1), (650, 110, .28), (2300, 220, .05)], 'm': [(270, 80, 1), (1000, 200, .06), (2200, 300, .03)]}
def choir(f, dur, vel=.5, vowel='o', voices=5, a=.45, r=.8, to=None):
    n = int(dur * SR); t = np.arange(n) / SR; out = np.zeros((n, 2)); mor = np.clip(t / max(.2, dur) * 1.4 - .2, 0, 1) if to else None
    for v in range(voices):
        cen = rng.normal(0, 7) + 4 * smooth(n, 2.2) + (12 + rng.uniform(-3, 5)) * np.sin(2 * np.pi * (5.1 + rng.uniform(-.5, .5)) * t + rng.uniform(0, 6)) * np.clip((t - .25) * 1.6, 0, 1) - 30 * np.exp(-t / rng.uniform(.05, .11))
        ph = 2 * np.pi * np.cumsum(f * 2 ** (cen / 1200)) / SR; sh = rng.uniform(.94, 1.07); y = additive(ph, f, n, lambda q, k: k ** -.75 * (.03 + forms(q * sh, VOW[vowel])), 4500)
        if to: y = y * (1 - mor) + mor * additive(ph, f, n, lambda q, k: k ** -.75 * (.03 + forms(q * sh, VOW[to])), 4500)
        y += .025 * bp(noise(n), 600, 3500, 1); d = int(rng.uniform(0, .05) * SR); y = np.roll(y * adsr(n, a * rng.uniform(.8, 1.3), .3, .9, r), d); y[:d] = 0; p = rng.uniform(.15, .85); out[:, 0] += y * np.sqrt(1 - p); out[:, 1] += y * np.sqrt(p)
    return out / voices ** .6 * vel * .8
def whale(f0, f1, dur, vel=.5, curve=1.6, growl=0.):
    """A long glide with a throat: harmonics through slowly moving formants."""
    n = int(dur * SR); t = np.linspace(0, 1, n); g = f0 * (f1 / f0) ** (t ** curve) * 2 ** ((25 * np.sin(2 * np.pi * 3.1 * t * dur) * t + 14 * smooth(n, 2)) / 1200); ph = 2 * np.pi * np.cumsum(g) / SR; y = np.zeros(n); c = 380 + 420 * np.sin(np.pi * t) ** 1.3
    for k in range(1, 15):
        q = g * k; y += k ** -.5 * (.12 + 1 / (1 + ((q - c) / 160) ** 2) + .4 / (1 + ((q - c * 2.6) / 260) ** 2)) * np.sin(k * ph + k)
    if growl: y *= 1 + growl * np.sin(2 * np.pi * 27 * t * dur + 2 * smooth(n, 3))
    return y * np.sin(np.pi * np.clip(t, 0, 1)) ** .6 * vel * .45

# ---------------------------------------------------------------- drums
def kick(vel=.7, f=52, d=.32):
    t = T(d * 2.4); ph = 2 * np.pi * np.cumsum(f * (1 + 1.6 * np.exp(-t / .018))) / SR; y = np.sin(ph) * np.exp(-t / d) + .12 * lp(noise(len(t)), 900) * np.exp(-t / .012); return fades(y * vel, .001, .05)
def drum(vel=.8, f=78, d=.55, skin=.35):
    """Big frame drum: membrane modes that sag in pitch as they die."""
    t = T(d * 3); y = np.zeros(len(t)); sag = 1 + .12 * np.exp(-t / .05)
    for r, a, k in ((1, 1, 1), (1.593, .5, .5), (2.136, .32, .36), (2.296, .22, .3), (2.653, .2, .24), (3.6, .1, .16)): y += a * np.exp(-t / (d * k)) * np.sin(2 * np.pi * np.cumsum(f * r * sag) / SR + r)
    y += skin * bp(noise(len(t)), 300, 2800, 1) * np.exp(-t / .02); return fades(y * vel * .55, .0006, .08)
def brush(vel=.4, d=.12, lo=1800, hi=9000, swish=False):
    t = T(d * 3); e = (np.sin(np.pi * np.clip(t / (d * 2.4), 0, 1)) ** 2 if swish else np.minimum(t / .004, 1) * np.exp(-t / (d * .55))); g = .6 + .4 * np.abs(smooth(len(t), 160)); return bp(noise(len(t)), lo, hi, 1) * e * g * vel * .5
def shaker(vel=.3): return brush(vel, .05, 4500, 13000)
def block(f=820, vel=.4): return modal(f, .25, [1, 2.4, 3.9], [1, .4, .2], [.035, .015, .01], vel, .3, 2500)

# ---------------------------------------------------------------- the room
@lru_cache(None)
def room(sec=1.6, dark=.5, pre=.012, size=1.0, s=7):
    r = np.random.default_rng(s); n = int((sec * 1.25 + pre) * SR); t = np.arange(n) / SR; out = np.zeros((n, 2))
    for ch in range(2):
        acc = np.zeros(n)
        for lo, hi, k in ((60, 250, 1.12), (250, 1000, 1.0), (1000, 3500, .78), (3500, 12000, .5 - .3 * dark)):
            acc += bp(r.standard_normal(n), lo, hi, 1) * np.exp(-6.9 * t / (sec * k)) * (1 - .55 * dark * (lo > 900))
        p = int(pre * SR); acc = np.concatenate([np.zeros(p), acc[:n - p] * np.clip(np.arange(n - p) / (.02 * size * SR), .15, 1)])
        for i in range(9): j = int((.006 + .042 * size * r.uniform() ** .8) * SR); acc[j] += r.choice([-1, 1]) * r.uniform(1.2, 3.2) * (1 - i * .07)
        out[:, ch] = acc
    return out / np.sqrt((out ** 2).sum(0).mean())
def verb(x, wet=.25, sec=1.6, dark=.5, pre=.012, size=1.0, tail=None):
    """x (n,2) or (n,). Adds the room; the length grows by the tail."""
    if x.ndim == 1: x = np.stack([x, x], 1)
    ir = room(sec, dark, pre, size); y = signal.fftconvolve(x, ir, axes=0); y[:len(x)] = y[:len(x)] * wet + x * (1 - wet * .35); y[len(x):] *= wet; return y if tail is None else y[:len(x) + int(tail * SR)]

# ---------------------------------------------------------------- loudness, limiter
def kweight(x):
    b1, a1 = [1.53512485958697, -2.69169618940638, 1.19839281085285], [1.0, -1.69065929318241, .73248077421585]; b2, a2 = [1.0, -2.0, 1.0], [1.0, -1.99004745483398, .99007225036621]; return signal.lfilter(b2, a2, signal.lfilter(b1, a1, x, axis=0), axis=0)
def lufs(x):
    """Integrated loudness, BS.1770 with both gates (the filter constants are for 48 kHz: close enough at 44.1)."""
    if x.ndim == 1: x = np.stack([x, x], 1) * .7071
    y = kweight(x) ** 2; w, h = int(.4 * SR), int(.1 * SR)
    if len(y) <= w: return -.691 + 10 * np.log10(y.mean(0).sum() + 1e-12)
    c = np.vstack([[0, 0], np.cumsum(y, 0)]); i = np.arange(0, len(y) - w, h); m = ((c[i + w] - c[i]) / w).sum(1); l = -.691 + 10 * np.log10(m + 1e-12); g = l > -70
    if not g.any(): return -99
    r = -.691 + 10 * np.log10(m[g].mean()) - 10; g &= l > r; return -.691 + 10 * np.log10(m[g].mean())
def limit(x, ceil=.84, look=.004, rel=.12):
    """Look-ahead limiter: never above ceil, no clicks."""
    m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); need = np.minimum(1, ceil / np.maximum(m, 1e-9))
    if need.min() >= 1: return x
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    w = int(look * SR) | 1; g = minimum_filter1d(need, 2 * w + 1); a = np.exp(-1 / (rel * SR)); hold = minimum_filter1d(g, int(rel * SR), origin=-(int(rel * SR) // 2) + 1) if False else g
    d = 1 - hold; rels = signal.lfilter([1], [1, -a], np.maximum(np.diff(d, prepend=0), 0)); d = np.maximum(d, np.minimum(rels, d.max())) if False else d
    g = uniform_filter1d(1 - d, w); return x * (g if x.ndim == 1 else g[:, None])
def clean(x): x = x - x.mean(0); return hp(x, 24, 1)
