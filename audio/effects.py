"""Every effect of the game. effects.py [name...] writes game/Assets/Resources/Audio/*.ogg"""
import sys, os, subprocess, tempfile, json
import numpy as np
from multiprocessing import Pool
import synth as s
from synth import SR, T, bp, lp, hp, noise, smooth, modal, fades
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'game', 'Assets', 'Resources', 'Audio')
R = lambda a, b: float(s.rng.uniform(a, b))
def mix(dur, *parts):
    """parts: (start seconds, sound, gain)"""
    y = np.zeros(int(dur * SR))
    for at, x, g in parts:
        i = int(at * SR); m = min(len(y) - i, len(x))
        if m > 0: y[i:i + m] += x[:m] * g
    return y
def add(y, at, x, g=1.0):
    i = int(at * SR); m = min(len(y) - i, len(x))
    if m > 0 and i >= 0: y[i:i + m] += x[:m] * g
def wet(x, w=.12, sec=.7, dark=.5): return s.verb(x, w, sec, dark, .006, .5).mean(1)

# ---------------------------------------------------------------- water: bubbles ring like small bells whose pitch climbs, sheets of water are noise
def bubble(f, d=.05, rise=.25, vel=1.0):
    t = T(d * 6); return vel * np.sin(2 * np.pi * np.cumsum(f * (1 + rise * t / (d * 3))) / SR) * np.exp(-t / d) * np.minimum(t / .0015, 1)
def cloud(dur, n, lo, hi, shape=2.0, vel=.5, start=0.0):
    y = np.zeros(int(dur * SR))
    for _ in range(int(n)): u = s.rng.uniform() ** shape; f = lo * (hi / lo) ** s.rng.uniform(); add(y, start + u * (dur - start) * .92, bubble(f, .9 * (300 / f) ** .5 * .03 + .004, R(.05, .5), vel * R(.2, 1) * (1 - .6 * u) * (lo / f) ** .25))
    return y
def patter(dur, n, vel=.3, lo=2500, hi=9000, shape=1.0, start=0.0):
    """Drops coming back down: tiny clicks, each with its own colour."""
    y = np.zeros(int(dur * SR)); k = s.rng.integers(int(start * SR), len(y) - 200, int(n)); a = s.rng.uniform(.1, 1, int(n)) ** 2 * (1 - (k / len(y)) ** shape); np.add.at(y, k, a); return vel * (bp(y, lo, hi, 1) * 9 + .5 * bp(y, 700, 2500, 1) * 9)
def splash(size, dur):
    t = T(dur); a = .004 + .035 * size; d = .07 + .5 * size; cr = np.abs(smooth(len(t), 500)) * .6 + .5; e = np.minimum(t / a, 1) * (np.exp(-t / d) + .16 * np.exp(-t / (d * 3)))
    hi = bp(noise(len(t)), 1500 - 700 * size, 7500, 1) * e * cr; mid = bp(noise(len(t)), 350, 1600, 1) * np.minimum(t / (a * .6), 1) * np.exp(-t / (d * .6)); th = np.sin(2 * np.pi * np.cumsum((150 - 80 * size) * (1 + .8 * np.exp(-t / .03))) / SR) * np.exp(-t / (.05 + .16 * size)) * np.minimum(t / .004, 1)
    y = .42 * hi + (.35 + .3 * size) * mid + (.3 + .75 * size) * th + cloud(dur, 14 + 70 * size, 260 - 120 * size, 1900, 1.6, .22, .02) + patter(dur, 60 + 900 * size, .25 + .2 * size, start=.05 + .2 * size, shape=.8)
    if size > .6: y += .5 * lp(noise(len(t)), 160) * np.minimum(t / .05, 1) * np.exp(-t / (.7 * size))
    return wet(fades(y, .001, dur * .3), .14 + .1 * size, .6 + 1.1 * size)
def dip(big):
    t = T(.55 + .5 * big); f = 340 / (1 + 2.2 * big); y = np.zeros(len(t)); add(y, 0, splash(.06 + .3 * big, .35 + .3 * big), .55)
    add(y, .02, bubble(f * R(.9, 1.1), .06 + .05 * big, .9, .9)); add(y, .09 + .05 * big, bubble(f * R(1.15, 1.4), .05 + .04 * big, .7, .55)); add(y, .0, modal(R(480, 560) / (1 + 1.6 * big), .4, [1, 2.32, 3.9, 5.7], [.5, .35, .2, .1], [.09, .05, .03, .02], .28, .1)); return fades(y, .001, .1)
def glug(size):
    """Air leaving a vessel: a run of big bubbles, each a little higher as it fills."""
    n = int(3 + 2 * size + R(0, 2)); f = R(170, 210) / (1 + 1.5 * size); gap = .085 + .06 * size; y = np.zeros(int((n * gap + .5) * SR)); at = .01
    for i in range(n): add(y, at, bubble(f * (1 + .13 * i) * R(.95, 1.06), .045 + .035 * size, 1.1, .8 * (1 - .07 * i))); add(y, at + .012, bubble(f * 2.4 * R(.9, 1.2), .018, .6, .22)); add(y, at, bp(noise(1200), 500, 2500, 1) * np.exp(-np.arange(1200) / 300), .09); at += gap * R(.8, 1.25)
    return fades(y + bp(y, 350, 900, 1) * .5, .001, .12)
def lift():
    y = np.zeros(int(1.1 * SR)); t = T(1.1); add(y, 0, bp(noise(int(.5 * SR)), 900, 6000, 1) * np.sin(np.linspace(0, np.pi, int(.5 * SR))) ** 2 * np.exp(-np.linspace(0, 3, int(.5 * SR))), .5)
    for i in range(16): add(y, .1 + .9 * s.rng.uniform() ** 1.2, bubble(R(700, 2400), .012, R(.2, .8), R(.08, .4)))
    return fades(y + patter(1.1, 90, .22, start=.05), .002, .3)
def whoosh(big):
    d = .42 + .5 * big; t = T(d); e = np.sin(np.pi * (t / d) ** (.62)) ** 2.2; c = (600 + 1500 * np.sin(np.pi * t / d)) / (1 + 1.4 * big); y = np.zeros(len(t)); n = noise(len(t))
    lo, md, hi = bp(n, 180, 520, 1), bp(n, 500, 1400, 1), bp(n, 1300, 3600, 1); w = np.sin(np.pi * t / d); y = lo * (.4 + .9 * big) + md * w * .9 + hi * w ** 3 * (.6 - .3 * big); y *= e * (1 + .25 * smooth(len(t), 30)); add(y, .02, bp(noise(len(t)), 2000, 7000, 1) * np.abs(smooth(len(t), 200)) * e, .12); return fades(y, .004, .05)
def on_solid(kind):
    y = splash(R(.2, .3), .8); 
    if kind == 'wood': add(y, 0, modal(R(150, 190), .5, [1, 1.7, 2.6, 3.9, 5.2], [1, .6, .5, .25, .12], [.07, .05, .04, .02, .015], .9, .3, 1200))
    if kind == 'stone': y = y * 1.1; add(y, 0, bp(noise(3000), 900, 4500, 1) * np.exp(-np.arange(3000) / 500), .7); add(y, .0, bubble(110, .03, 0, .5))
    if kind == 'copper': add(y, 0, modal(R(255, 285), 1.4, [1, 1.52, 2.31, 2.9, 4.12, 5.6, 7.2], [.8, .6, .5, .35, .25, .15, .1], [.5, .38, .26, .2, .12, .08, .05], .75, .2, 2500)); add(y, .16, glug(.5), .8)
    if kind == 'tile': add(y, 0, modal(R(760, 840), .6, [1, 1.9, 2.7, 4.4], [.6, .4, .3, .15], [.09, .06, .04, .02], .5, .3, 3500)); add(y, .1, cloud(.6, 12, 400, 1400, 1.2, .4))
    if kind == 'kettle': add(y, 0, modal(R(118, 130), 1.6, [1, 1.62, 2.4, 3.3, 4.7], [1, .5, .4, .25, .15], [.6, .4, .3, .2, .1], .8, .15, 1200)); add(y, .12, hiss(.9, .25), .7)
    return wet(fades(y, .0005, .2), .14, .7)
def hiss(d, a=.1):
    t = T(d); e = np.minimum(t / (a * .3), 1) * np.exp(-t / (d * .35)); return fades((bp(noise(len(t)), 2500, 11000, 1) * (.8 + .3 * smooth(len(t), 25)) + .3 * bp(noise(len(t)), 500, 1800, 1)) * e, .005, d * .4) * .7
def skip():
    y = np.zeros(int(.5 * SR)); add(y, 0, bubble(R(480, 620), .028, 1.6, .9)); add(y, .03, bubble(R(900, 1200), .015, 1, .4)); add(y, 0, bp(noise(4000), 1800, 8000, 1) * np.exp(-np.arange(4000) / 700), .5); return fades(y + patter(.5, 30, .2, start=.05), .0005, .1)
def plop(f): y = np.zeros(int(.6 * SR)); add(y, 0, bubble(f, .05, 1.5, 1)); add(y, .11, bubble(f * 1.9, .025, 1, .35)); return wet(fades(y + .3 * splash(.03, .6)[:len(y)], .0005, .15), .15, .8)

# ---------------------------------------------------------------- rewards and paper
SCALE = [74, 76, 78, 81, 83, 86, 88, 90]     # D pentatonic: any two of them agree
def clean(i): f = s.mtof(SCALE[i]); y = s.glock(f, 1.9, .55); add(y, 0, s.bell(f / 2, 1.9, .5), .5); add(y, .004, s.kalimba(f, 1.4, .4), .5); return wet(y, .22, 1.3, .3)
def coin(): 
    y = np.zeros(int(.5 * SR)); f = R(2300, 2900)
    for k, at in enumerate((0, R(.035, .06))): add(y, at, modal(f * (1 + .19 * k), .4, [1, 1.47, 2.09, 2.56, 3.4], [.5, .7, .4, .3, .2], [.09, .07, .06, .04, .02], .5, .2, 7000))
    return fades(y, .0004, .1)
def tally(): y = np.zeros(int(.16 * SR)); add(y, 0, modal(R(1900, 2300), .12, [1, 1.7, 2.9], [.6, .4, .3], [.02, .012, .008], .5, .5, 4000)); return y
def till():
    y = np.zeros(int(1.3 * SR)); add(y, 0, modal(320, .2, [1, 2.1, 3.7], [1, .5, .3], [.03, .02, .01], .7, .6, 2000)); add(y, .07, bp(noise(2600), 700, 4000, 1) * np.exp(-np.arange(2600) / 700), .35); add(y, .1, s.bell(1568 * R(.99, 1.01), 1.1, .7), .75); add(y, .1, s.glock(3136, .8, .3), .5); 
    for k in range(5): add(y, .2 + .045 * k + R(0, .015), coin(), .22)
    return wet(fades(y, .0004, .2), .12, .6)
def stamp(): y = np.zeros(int(.45 * SR)); add(y, 0, bubble(95, .035, -.3, 1.1)); add(y, 0, bp(noise(3500), 250, 2200, 1) * np.exp(-np.arange(3500) / 420), .8); add(y, .11, bp(noise(1500), 1200, 5000, 1) * np.exp(-np.arange(1500) / 300), .16); return wet(y, .1, .4)
def page():
    d = R(.28, .38); t = T(d); e = np.sin(np.pi * (t / d) ** .7) ** 1.5; y = bp(noise(len(t)), 1800, 10000, 1) * e * (.3 + np.abs(smooth(len(t), 70)) ** 1.6); add(y, d * .7, bp(noise(900), 900, 5000, 1) * np.exp(-np.arange(900) / 160), .5); return fades(y, .004, .05)
def click(f=900): return fades(modal(f * R(.95, 1.05), .12, [1, 2.6, 4.1], [1, .4, .2], [.018, .01, .006], .6, .4, 3000), .0003, .03)
def deny(): y = np.zeros(int(.4 * SR)); add(y, 0, s.marimba(s.mtof(50), .4, .7)); add(y, .11, s.marimba(s.mtof(49), .3, .6)); add(y, 0, bp(noise(1500), 200, 900, 1) * np.exp(-np.arange(1500) / 300), .3); return fades(y, .0005, .1)
def arp(notes, gap, fn, dur=2.0, w=.25): 
    y = np.zeros(int(dur * SR))
    for i, m in enumerate(notes): add(y, i * gap, fn(s.mtof(m)), 1)
    return wet(fades(y, .0005, .4), w, 1.4, .3)

# ---------------------------------------------------------------- iron, wood, steam
def creak(d, f0, f1, rough=1.0):
    """Stick and slip: a train of clicks whose rate glides, through the wood's own resonances."""
    n = int(d * SR); rate = np.interp(np.linspace(0, 1, n), [0, .3, .7, 1], [f0, f1, f1 * R(.8, 1.2), f0 * .8]) * (1 + .12 * smooth(n, 9) * rough); ph = np.cumsum(rate) / SR; tick = np.diff(np.floor(ph), prepend=0) > 0; x = np.zeros(n); x[tick] = s.rng.uniform(.5, 1, tick.sum()); y = np.zeros(n)
    for f, q, a in ((R(380, 460), 9, 1), (R(720, 900), 11, .8), (R(1300, 1600), 12, .5), (R(2400, 2900), 10, .25)): b, aa = s.signal.iirpeak(f, q, fs=SR); y += a * s.signal.lfilter(b, aa, x) * 12
    e = np.sin(np.pi * np.linspace(0, 1, n) ** .7) ** .8 * (.7 + .3 * smooth(n, 6)); return wet(fades(y * e, .005, .08), .12, .5)
def clank(f=310): y = modal(f * R(.95, 1.06), .9, [1, 1.41, 2.09, 2.83, 3.71, 5.1, 6.9], [1, .7, .6, .5, .3, .2, .15], [.22, .18, .12, .1, .07, .04, .03], .7, .5, 2500); add(y, R(.03, .05), modal(f * 1.36, .4, [1, 1.7, 2.6], [.6, .4, .3], [.08, .06, .04], .4, .3)); return wet(y, .14, .6)
def chain(d=1.6, low=1.0):
    y = np.zeros(int(d * SR)); at = 0.0
    while at < d - .3: add(y, at, modal(R(210, 620) * low, .5, [1, 1.47, 2.3, 3.3, 4.9], [1, .7, .5, .35, .2], [.1, .08, .06, .04, .02], R(.2, .7), .5, 2200)); at += R(.03, .16)
    add(y, 0, creak(d * .9, 24 * low, 40 * low), .6); return wet(fades(y, .002, .3), .2, 1.1)
def pump():
    y = np.zeros(int(1.0 * SR)); add(y, 0, creak(.26, 60, 95), .35); add(y, .24, modal(R(140, 160), .3, [1, 2.2, 3.4], [1, .5, .3], [.06, .04, .02], .7, .4, 1500)); n = int(.42 * SR); add(y, .28, bp(noise(n), 400, 3200, 1) * np.sin(np.linspace(0, np.pi, n)) ** 1.4 * np.abs(1 + .5 * smooth(n, 30)), .5); add(y, .34, glug(.35), .55); return fades(y, .001, .12)
def siphon(d=1.8):
    y = .5 * cloud(d, 60, 160, 900, 1.0, .5); at = .05
    while at < d - .35: add(y, at, bubble(R(110, 190), .06, R(.8, 1.6), R(.4, .9))); at += R(.09, .24)
    n = len(y); y += .16 * bp(noise(n), 500, 2600, 1) * np.abs(smooth(n, 12)); return fades(y, .08, .3)
def mirror(): return wet(modal(R(2700, 3300), 1.2, [1, 1.51, 2.27, 3.1], [.7, .5, .3, .15], [.5, .3, .18, .1], .5, .3, 9000), .3, 1.6, .2)
def duchess(): 
    y = np.zeros(int(1.1 * SR))
    for k in range(3): add(y, k * R(.22, .28), modal(R(95, 115), .4, [1, 1.9, 2.8, 4.4], [1, .6, .4, .2], [.09, .06, .04, .02], .8, .5, 900)); add(y, k * .25 + .06, hiss(.24, .06), .55)
    return wet(y, .12, .6)
def squeak(): return creak(R(.18, .3), R(260, 340), R(420, 560), .6)
def ice(): 
    y = np.zeros(int(1.0 * SR)); at = 0.0
    for k in range(9): x = modal(R(1100, 3800), .4, [1, 1.63, 2.44, 3.9], [.7, .5, .4, .2], [.05, .03, .02, .01], R(.2, .8), 1.0, 6000); add(y, at, x); at += R(.004, .09) * (1 + k * .15)
    add(y, 0, bubble(140, .04, -.5, .7)); return wet(fades(y, .0003, .2), .2, 1.0, .2)

# ---------------------------------------------------------------- alive
def gull(kind):
    y = np.zeros(int(1.9 * SR)); n = 1 if kind == 0 else (3 if kind == 1 else 5); at = .02
    for k in range(n):
        d = .62 if n == 1 else (.32 if n == 3 else .17); d *= R(.9, 1.12); t = np.linspace(0, 1, int(d * SR)); top = R(1250, 1450) * (1 - .03 * k); f = top * (.62 + .38 * np.sin(np.pi * np.clip(t * 1.25, 0, 1)) ** .7 - .1 * t) * (1 + .012 * smooth(len(t), 40)); ph = 2 * np.pi * np.cumsum(f) / SR; x = np.zeros(len(t))
        for h in range(1, 9): fr = f * h; x += np.sin(h * ph) * h ** -.35 * (.12 + 1 / (1 + ((fr - 2700) / 800) ** 2) + .5 / (1 + ((fr - 5200) / 900) ** 2))
        x *= 1 + .5 * np.sin(2 * np.pi * R(48, 66) * t * d) * (t > .35); x = np.tanh(x * 1.3) * np.sin(np.pi * t ** .8) ** .7; add(y, at, x, .5); at += d * R(1.02, 1.25)
    return wet(fades(y, .004, .3), .22, 1.5, .4)
def step(kind):
    y = np.zeros(int(.35 * SR)); f = {'cobble': (900, 5200, 260), 'sand': (500, 3800, 1500), 'wood': (250, 1700, 420)}[kind]
    for at, g in ((0, 1), (R(.05, .08), .6)): n = int(f[2] * 6); e = np.exp(-np.arange(n) / f[2]) if kind != 'sand' else np.sin(np.linspace(0, np.pi, n)) ** 2 * np.abs(smooth(n, 200)); add(y, at, bp(noise(n), f[0], f[1], 1) * e, g * .6); add(y, at, bubble(120 if kind != 'wood' else R(170, 210), .018 if kind != 'wood' else .035, -.3, g), .5 if kind != 'sand' else .15)
    return fades(y, .0005, .06)
def cheer(d=2.6):
    y = np.zeros(int(d * SR)); 
    for v in range(26):
        f = R(150, 420); at = R(0, .35); L = R(.7, 1.7); n = int(L * SR); t = np.linspace(0, 1, n); g = f * (1 + .5 * np.sin(np.pi * t ** .6) ** 1.5) * (1 + .02 * smooth(n, 7)); ph = 2 * np.pi * np.cumsum(g) / SR; sh = R(.9, 1.15); x = np.zeros(n)
        for h in range(1, int(4500 / f)): q = f * 1.4 * h * sh; x += np.sin(h * ph + h) * h ** -.6 * s.forms(np.array([q]), [(700, 140, 1), (1150, 160, .8), (2600, 300, .3)])[0]
        add(y, at, (x + .25 * bp(noise(n), 700, 3200, 1)) * np.sin(np.pi * t ** .55) ** 1.1, .1)
    for k in range(60): add(y, .3 + (d - .8) * s.rng.uniform() ** .8, bp(noise(700), 800, 3800, 1) * np.exp(-np.arange(700) / 120), R(.1, .35))
    return wet(fades(y, .01, .6), .2, 1.0)
def meow(): 
    d = .62; t = T(d); u = t / d; f = 520 * (1 + .45 * np.sin(np.pi * u ** .8)); ph = 2 * np.pi * np.cumsum(f * (1 + .01 * smooth(len(t), 9))) / SR; c = 600 + 1300 * np.sin(np.pi * u) ** 1.2; y = np.zeros(len(t))
    for h in range(1, 12): y += np.sin(h * ph) * h ** -.6 * (.08 + 1 / (1 + ((f * h - c) / 260) ** 2) + .4 / (1 + ((f * h - 2900) / 400) ** 2))
    return wet(y * np.sin(np.pi * u ** .7) ** .8 * .5, .12, .6)
def purr():
    d = 2.4; t = T(d); br = np.where((t % 1.2) < .62, 1.0, .72); am = np.maximum(0, np.sin(2 * np.pi * 25.5 * t + .6 * smooth(len(t), 2))) ** 3; y = (lp(noise(len(t)), 420) * 1.6 + .35 * bp(noise(len(t)), 500, 1500, 1)) * am * br; return fades(y, .15, .4)
def whale(i):
    y = np.zeros(int(4.6 * SR)); a = [(130, 420, 2.4), (360, 120, 2.6), (90, 240, 3.2), (520, 300, 1.8)][i % 4]; add(y, .05, s.whale(a[0], a[1], a[2], 1, 1.4, .15 * (i == 2))); add(y, a[2] * .85, s.whale(a[1], a[1] * 1.7 if i % 2 else a[1] * .5, 1.5, .7, .8)); return s.verb(y, .5, 3.4, .7, .03, 2.4).mean(1)[:int(6.2 * SR)] * np.interp(np.arange(min(int(6.2 * SR), 10**9)), [0, 4.6 * SR, 6.2 * SR], [1, 1, 0])[:int(6.2 * SR)]
def wood(): y = np.zeros(int(.5 * SR)); add(y, 0, modal(R(150, 230), .4, [1, 1.62, 2.7, 4.1], [1, .6, .4, .2], [.06, .045, .03, .02], .8, .4, 1100)); return wet(y, .12, .5)

# ---------------------------------------------------------------- loops: rendered longer than needed; the head and tail are cross-faded by Sound.cs (1 s, equal power)
X = 1.0
STEADY = {'engine', 'beam'}   # exactly periodic: the overlap is the same wave twice, so the fades must add to one, not their squares
def loop(y, steady=False):
    """Fade the first and last second along a sine so that two copies overlapped by one second keep the same power."""
    n = int(X * SR); w = np.ones(len(y)); r = np.sin(np.linspace(0, np.pi / 2, n)) ** (2 if steady else 1); w[:n] = r; w[-n:] = r[::-1]; return y * (w if y.ndim == 1 else w[:, None])
def st(f): return np.stack([f(), f()], 1)
def wind():
    d = 13.0; g = .55 + .22 * smooth(int(d * SR), .35) + .1 * smooth(int(d * SR), 1.4)
    def one():
        n = int(d * SR); x = noise(n); y = .9 * bp(x, 120, 420, 1) * g; 
        for f, q in ((430, 6), (690, 9), (1130, 12)): fr = f; b, a = s.signal.iirpeak(fr, q, fs=SR); y += .8 * s.signal.lfilter(b, a, x) * np.clip(g - .28 + .2 * smooth(n, .6), 0, 2) ** 2
        return y + .10 * bp(x, 1500, 5000, 1) * g ** 2
    return st(one)
def sea():
    d = 15.0; n = int(d * SR); t = np.arange(n) / SR
    def one():
        y = .5 * lp(noise(n), 260, 1) * (.6 + .2 * smooth(n, .4))
        for k in range(5): c = k * 3.1 + R(0, .8); e = np.exp(-np.clip(c + .9 - t, 0, 99) * 2.2) * np.exp(-np.clip(t - c - .9, 0, 99) * 1.1); y += bp(noise(n), 350, 3800, 1) * e * R(.25, .45) * (.8 + .2 * smooth(n, 20))
        for k in range(70): add(y, R(0, d - .4), bubble(R(260, 1100), R(.012, .04), R(.3, 1.4), R(.03, .2)))
        return y
    return st(one)
def deep():
    d = 16.0; n = int(d * SR)
    def one(): 
        y = lp(noise(n), 110) * (1.2 + .4 * smooth(n, .3)) + .12 * bp(noise(n), 200, 700, 1) * (1 + .5 * smooth(n, .5)); 
        for f in (41, 61.5, 82.6): y += .1 * np.sin(2 * np.pi * np.cumsum(f * (1 + .004 * smooth(n, .4))) / SR) * (1 + .5 * smooth(n, .2))
        for k in range(16): add(y, R(0, d - 1), bubble(R(180, 500), .06, .6, R(.03, .12)))
        return y
    y = s.verb(st(one), .35, 2.6, .8, .02, 2); return y[int(1.5 * SR):int((d - .5) * SR)]
def rumble(): 
    n = int(9 * SR); return (lp(noise(n), 85) * (1.4 + .5 * smooth(n, 1.6)) + .5 * bp(noise(n), 60, 210, 1) * np.abs(smooth(n, 7)) + .08 * bp(noise(n), 400, 1600, 1) * np.abs(smooth(n, 20)))
def engine():
    """Eight beats a loop second pair: chuff, clank, chuff, hiss. Exactly periodic so the overlap lines up."""
    beat = .5; n = int((8 * beat + X) * SR); y = np.zeros(n)
    s.seed(5); one = [bp(noise(int(.3 * SR)), 180, 2600, 1) * np.exp(-T(.3) / .06) * np.minimum(T(.3) / .012, 1) for _ in range(4)]; kn = modal(210, .3, [1, 1.7, 2.9, 4.2], [1, .6, .4, .2], [.05, .04, .02, .01], .5, .4); pl = modal(620, .2, [1, 2.3], [.5, .3], [.03, .02], .3, .3)
    for k in range(-1, 22): 
        at = k * beat / 2
        for tt, x, g in ((at, one[k % 4], .8 if k % 2 == 0 else .45), (at + .03, bubble(62, .07, -.2, 1), .55 if k % 2 == 0 else .2)): 
            if tt >= 0: add(y, tt, x, g)
        if k % 2 == 1 and at >= 0: add(y, at + .05, kn, .6)
        if k % 4 == 3 and at >= 0: add(y, at + .12, pl, .7)
    return y
def murmur():
    d = 11.0; n = int(d * SR); y = np.zeros((n, 2))
    for v in range(22):
        f = R(95, 230); at = R(-.5, .5); p = R(.1, .9)
        while at < d:
            L = R(.12, .3); m = int(L * SR); q = np.linspace(0, 1, m); g = f * (1 + .12 * np.sin(np.pi * q + R(0, 3))) * R(.92, 1.12); ph = 2 * np.pi * np.cumsum(g) / SR; F = [(R(350, 750), 110, 1), (R(900, 1900), 170, .5)]; x = np.zeros(m)
            for h in range(1, 14): x += np.sin(h * ph) * h ** -.7 * s.forms(np.array([f * h]), F)[0]
            x = x * np.sin(np.pi * q) ** .8
            if s.rng.uniform() < .3: x += .5 * bp(noise(m), 2500, 7000, 1) * np.sin(np.pi * q) ** 4
            i = int(at * SR)
            if i >= 0 and i + m < n: y[i:i + m, 0] += x * np.sqrt(1 - p) * .2; y[i:i + m, 1] += x * np.sqrt(p) * .2
            at += L * R(.95, 1.3) + (R(.3, 1.6) if s.rng.uniform() < .14 else 0)
    z = s.verb(y, .3, .9, .5); return z[:n]
def squall():
    d = 8.0; n = int(d * SR); t = np.arange(n) / SR
    def one(): c = .5 + .5 * np.sin(2 * np.pi * 1.0 * t + R(0, .5)); x = noise(n); return 1.1 * lp(x, 240) + bp(x, 300, 900, 1) * (.4 + .5 * c) + bp(x, 900, 3000, 1) * (.15 + .3 * c ** 2) + .2 * bp(noise(n), 3000, 9000, 1) * np.abs(smooth(n, 60))
    return st(one)
def beam():
    d = 7.0; n = int(d * SR); t = np.arange(n) / SR; y = np.zeros((n, 2))
    for i, f in enumerate((110, 165, 220.5, 331, 441, 662)): y[:, i % 2] += np.sin(2 * np.pi * f * t + i) * (.5 / (i + 1) ** .6) * (1 + .3 * np.sin(2 * np.pi * (.5 + .5 * (i % 3)) * t + i)); y[:, (i + 1) % 2] += .5 * np.sin(2 * np.pi * (f + 1) * t + i) * (.5 / (i + 1) ** .6)
    return y + .06 * np.stack([bp(noise(n), 3000, 9000, 1), bp(noise(n), 3000, 9000, 1)], 1) * (1 + .5 * np.sin(2 * np.pi * 8 * t))[:, None]
def tide():
    d = 10.0; n = int(d * SR)
    def one(): x = noise(n); return 1.5 * lp(x, 130) * (1 + .3 * smooth(n, 1)) + .9 * bp(x, 150, 700, 1) * (.8 + .3 * smooth(n, 1.5)) + .45 * bp(noise(n), 700, 5000, 1) * (.7 + .35 * smooth(n, 3)) + .25 * patter(d, 4000, .3, shape=50)
    return st(one)

# ---------------------------------------------------------------- the end
def heave_creak():
    d = 3.2; y = np.zeros(int(d * SR)); add(y, 0, creak(3.0, 14, 34), 1.1); add(y, .2, creak(2.6, 31, 58), .5); add(y, 0, chain(2.8, .5), .5); t = T(d); y += .7 * lp(noise(len(t)), 90) * np.sin(np.pi * t / d); add(y, .3, s.whale(52, 74, 2.6, .8, 1.2, .3), .8); return s.verb(fades(y, .02, .5), .3, 2.4, .7, .02, 2).mean(1)[:int(4.2 * SR)]
def heave(): y = np.zeros(int(1.6 * SR)); add(y, 0, s.drum(1, 58, .7)); add(y, .01, s.kick(.9, 40, .5)); add(y, .02, clank(120), .4); return s.verb(fades(y, .001, .2), .28, 2.0, .6, .015, 2).mean(1)[:int(2.6 * SR)]
def plug():
    """The biggest cork in the world."""
    y = np.zeros(int(3.4 * SR)); t = T(.3); add(y, 0, creak(.55, 40, 190), .5); f = 60 * (260 / 60) ** (t / .09).clip(0, 1); x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-np.clip(t - .05, 0, 9) / .07) * np.minimum(t / .004, 1); add(y, .58, x, 1.5); add(y, .58, bp(noise(len(t)), 300, 3000, 1) * np.exp(-t / .03), .8); add(y, .66, bubble(74, .3, .9, 1.1)); add(y, .7, splash(1, 2.4), .5); return s.verb(y, .3, 2.6, .6, .02, 2.5).mean(1)[:int(5 * SR)]
def drain():
    """A bath emptying, a thousand metres of it, timed to the picture (plug at 0, water gone at 14): gurgles that quicken, a whirlpool sucking air, one enormous slurp; and then, in the silence, two afterthoughts."""
    d = 19.5; n = int(d * SR); t = np.arange(n) / SR; y = np.zeros(n); g = np.interp(t, [0, 1.5, 8, 11.5, 12.6], [0, .8, 1, .7, 0]); y += (lp(noise(n), 120) * 1.0 + .5 * bp(noise(n), 200, 900, 1) * np.abs(smooth(n, 4)) + .22 * bp(noise(n), 900, 3500, 1) * np.abs(smooth(n, 9))) * g
    at = .5
    while at < 11: k = at / 11; f = R(62, 100) * (1 + 1.5 * k ** 2); add(y, at, bubble(f, .13 - .06 * k, R(.9, 1.9), R(.6, 1.1))); add(y, at + .03, bubble(f * 2.3, .05, 1.2, .35)); at += R(.28, .5) * (1 - .72 * k)
    m = int(4.2 * SR); q = np.linspace(0, 1, m); rate = 11 * (7.0 ** (q ** 1.4)); ph = np.cumsum(rate) / SR; am = np.maximum(0, 1 - 2.2 * (ph % 1)) ** 1.2; f = 150 * (6.2 ** (q ** 1.7)); p2 = 2 * np.pi * np.cumsum(f * (1 + .3 * (ph % 1))) / SR; x = (np.sin(p2) + .5 * np.sin(2.02 * p2) + .3 * np.sin(3.1 * p2)) * am; x += .7 * bp(noise(m), 500, 4000, 1) * am * (.3 + q); add(y, 9.7, x * np.interp(q, [0, .12, .85, 1], [0, 1, 1, 0]), .95)
    for at, f, g in ((14.3, 118, .9), (16.6, 88, .55), (16.95, 205, .4)): add(y, at, bubble(f, .1, 1.8, g)); add(y, at + .14, bubble(f * 1.7, .06, 1.6, g * .6))
    z = s.verb(fades(y, .3, .5), .34, 3.0, .6, .02, 2.6)[:int(21 * SR)]; k = int(1.5 * SR); z[-k:] *= np.linspace(1, 0, k)[:, None]; return z
def wade():
    y = np.zeros(int(.8 * SR)); n = int(.42 * SR); add(y, 0, bp(noise(n), 350, 3200, 1) * np.sin(np.linspace(0, np.pi, n)) ** 1.6 * (1 + .5 * smooth(n, 25)), .5); add(y, .05, bubble(R(210, 300), .04, 1.2, .6)); add(y, .16, bubble(R(380, 520), .025, 1.0, .35)); return fades(y + cloud(.8, 16, 400, 1800, 1.3, .25, .08) + patter(.8, 60, .18, start=.1), .003, .2)
def oar():
    y = np.zeros(int(1.5 * SR)); add(y, 0, creak(.3, 45, 80), .5); add(y, .22, modal(R(150, 180), .3, [1, 1.8, 2.9], [1, .5, .3], [.05, .03, .02], .5, .3, 1000)); add(y, .3, wade(), .9); add(y, .7, bp(noise(int(.6 * SR)), 300, 1800, 1) * np.sin(np.linspace(0, np.pi, int(.6 * SR))) ** 2, .3); return fades(y + patter(1.5, 50, .15, start=.8), .002, .3)
def moonbeat():
    """The moon leaning on the chain: a low drum and one wet glass."""
    y = np.zeros(int(2.0 * SR)); add(y, 0, s.drum(.8, 48, .6, .1)); add(y, 0, s.glass(s.mtof(74), 1.6, .5, .05, 1.3), .45); add(y, .02, s.glass(s.mtof(81), 1.4, .35, .06, 1.1), .3); return wet(y, .3, 2.2)
def surge():
    d = 4.5; t = T(d); e = np.interp(t, [0, 1.4, 2.2, d], [0, .8, 1, 0]) ** 1.5; y = 1.4 * lp(noise(len(t)), 140) * e + bp(noise(len(t)), 200, 1200, 1) * e * (.8 + .3 * smooth(len(t), 6)); add(y, 1.6, splash(1, 2.8), .9); return s.verb(y, .25, 2.2, .5, .02, 2).mean(1)[:int(5.5 * SR)] * np.interp(np.arange(int(5.5 * SR)), [0, 4 * SR, 5.5 * SR], [1, 1, 0])
def spout():
    d = 1.9; t = T(d); e = np.minimum(t / .03, 1) * np.exp(-t / .45); y = (bp(noise(len(t)), 250, 1100, 1) * 1.1 + bp(noise(len(t)), 1100, 6500, 1) * .7) * e * (1 + .3 * smooth(len(t), 40)); add(y, 0, bubble(105, .2, .5, .7)); add(y, .4, patter(1.4, 700, .5)); return wet(fades(y, .004, .5), .2, 1.4)
def wake(): 
    y = np.zeros(int(2.6 * SR))
    for k, m in enumerate((69, 74, 76, 81)): add(y, .13 * k, s.glass(s.mtof(m), 1.9, .5, .12, 1.2), .6); add(y, .13 * k, s.kalimba(s.mtof(m + 12), 1.4, .4), .4)
    return wet(y, .4, 2.6)
def bellbuoy(): y = np.zeros(int(5.5 * SR)); add(y, 0, s.bell(392 * R(.995, 1.005), 4.5, .8)); add(y, R(.7, 1.1), s.bell(392, 4, .45)); return s.verb(y, .3, 2.2, .5).mean(1)[:int(5.5 * SR)] * np.interp(np.arange(int(5.5 * SR)), [0, 4 * SR, 5.5 * SR], [1, 1, 0])
def tram(): y = np.zeros(int(1.8 * SR)); add(y, 0, s.bell(988, 1.2, .8)); add(y, .2, s.bell(988, 1.3, .8)); return wet(fades(y, .0004, .3), .2, 1.0)

def mutter():
    """Somebody talking behind a scarf: vowels on a low reed, one per syllable."""
    k = int(s.rng.integers(3, 6)); y = np.zeros(int((k * .16 + .3) * SR)); at = .01; f0 = R(125, 170)
    for j in range(k):
        L = R(.1, .17); m = int(L * SR); q = np.linspace(0, 1, m); g = f0 * (1.12 - .2 * j / k) * R(.92, 1.12) * (1 + .1 * np.sin(np.pi * q)); ph = 2 * np.pi * np.cumsum(g) / SR; F = [(R(330, 700), 100, 1), (R(850, 1900), 160, .6), (2600, 300, .15)]; x = np.zeros(m)
        for h in range(1, 22): x += np.sin(h * ph + h) * h ** -.6 * s.forms(np.array([f0 * h]), F)[0]
        add(y, at, x * np.sin(np.pi * q ** .7) ** .7, .5); add(y, at, bp(noise(700), 2200, 7000, 1) * np.exp(-np.arange(700) / 180), .1 * R(0, 1)); at += L * R(.95, 1.25)
    return wet(fades(lp(y, 3200, 1), .003, .08), .1, .5)

# name: (function, variations, loudness trim in dB against its class, kind)   kind: s short mono, w stereo one-shot, l loop
E = {}
def reg(name, fn, n=1, lev=-14, kind='s'): E[name] = (fn, n, lev, kind)
reg('dip', lambda i: dip(0), 5, -17); reg('dip_big', lambda i: dip(.5), 4, -16); reg('dip_huge', lambda i: dip(1), 3, -14); reg('glug', lambda i: glug([0, .2, .1, .3][i]), 4, -17); reg('glug_big', lambda i: glug([.7, .85, 1][i]), 3, -15.5); reg('mutter', lambda i: mutter(), 5, -21); reg('lift', lambda i: lift(), 5, -20)
reg('whoosh', lambda i: whoosh(R(0, .25)), 5, -19); reg('whoosh_big', lambda i: whoosh(R(.7, 1)), 4, -17); reg('splash_small', lambda i: splash(R(.08, .16), .6), 6, -17); reg('splash_medium', lambda i: splash(R(.28, .4), 1.1), 5, -15.5); reg('splash_large', lambda i: splash(R(.55, .68), 1.7), 4, -14); reg('splash_huge', lambda i: splash(1, 2.8), 3, -12.5)
reg('skip', lambda i: skip(), 5, -18); reg('on_wood', lambda i: on_solid('wood'), 4, -16); reg('on_stone', lambda i: on_solid('stone'), 4, -16); reg('mouth_copper', lambda i: on_solid('copper'), 5, -15); reg('mouth_tile', lambda i: on_solid('tile'), 5, -15.5); reg('mouth_kettle', lambda i: on_solid('kettle'), 5, -15); reg('plop', lambda i: plop(R(260, 420)), 4, -19); reg('drip', lambda i: plop(R(900, 1500)), 5, -24)
reg('bell', clean, 8, -17); reg('coin', lambda i: coin(), 5, -21); reg('tally', lambda i: tally(), 4, -26); reg('buy', lambda i: till(), 3, -17); reg('stamp', lambda i: stamp(), 3, -17); reg('letter', lambda i: arp([74, 81], .16, lambda f: s.mandolin(f, 1.4, .6)), 1, -19); reg('chime', lambda i: arp([[74, 78, 81, 86], [79, 83, 86, 91]][i], .09, lambda f: s.glock(f, 1.6, .5)), 2, -18); reg('milestone', lambda i: arp([62, 69, 74, 78, 81, 86], .1, lambda f: s.mandolin(f, 1.6, .6) + .6 * s.glock(f, 1.6, .5)[:int(1.6 * SR)], 2.6), 1, -16)
reg('click', lambda i: click(), 4, -23); reg('hover', lambda i: click(1500) * .5, 3, -31); reg('open', lambda i: arp([62, 69], .07, lambda f: s.pizz(f, .8), 1.0, .12), 2, -20); reg('close', lambda i: arp([69, 62], .07, lambda f: s.pizz(f, .8), 1.0, .12), 2, -20); reg('page', lambda i: page(), 5, -21); reg('deny', lambda i: deny(), 3, -19)
reg('pump', lambda i: pump(), 5, -19); reg('siphon', lambda i: siphon(), 4, -20); reg('creak', lambda i: creak(R(.5, 1.0), R(26, 45), R(55, 95)), 6, -20); reg('clank', lambda i: clank(R(260, 420)), 5, -18); reg('chain', lambda i: chain(), 4, -18); reg('hiss', lambda i: hiss(R(.7, 1.3)), 4, -21); reg('mirror', lambda i: mirror(), 4, -21); reg('duchess', lambda i: duchess(), 3, -17); reg('squeak', lambda i: squeak(), 4, -23)
reg('gull', lambda i: gull(i % 3), 6, -20); reg('wood', lambda i: wood(), 4, -19); reg('ice', lambda i: ice(), 5, -17); reg('whale', whale, 4, -16); reg('bellbuoy', lambda i: bellbuoy(), 2, -20); reg('trambell', lambda i: tram(), 2, -19); reg('cheer', lambda i: cheer(), 3, -17); reg('purr', lambda i: purr(), 1, -24); reg('meow', lambda i: meow(), 3, -21)
for k in ('cobble', 'sand', 'wood'): reg('step_' + k, lambda i, k=k: step(k), 5, -24)
reg('wade', lambda i: wade(), 5, -21); reg('oar', lambda i: oar(), 4, -20); reg('moonbeat', lambda i: moonbeat(), 2, -19); reg('surge', lambda i: surge(), 1, -14); reg('spout', lambda i: spout(), 2, -16); reg('wake', lambda i: wake(), 1, -18)
reg('heave', lambda i: heave(), 3, -13); reg('heave_creak', lambda i: heave_creak(), 3, -15); reg('plug', lambda i: plug(), 1, -11.5); reg('drain', lambda i: drain(), 1, -14, 'w')
for k, f, v in (('wind', wind, -22), ('sea', sea, -23), ('deep', deep, -22), ('rumble', rumble, -19), ('engine', engine, -21), ('murmur', murmur, -23), ('squall', squall, -17), ('beam', beam, -23), ('tide', tide, -15)): reg('loop_' + k, lambda i, f=f, k=k: loop(f(), k in STEADY), 1, v, 'l')

def level(x, target, ceil=.84):
    """Loudest 100 ms (K weighted) to the target, then a limiter."""
    k = s.kweight(x); p = k ** 2 if x.ndim == 1 else (k ** 2).sum(1); w = min(int(.1 * SR), len(p)); c = np.concatenate([[0], np.cumsum(p)]); m = ((c[w:] - c[:-w]) / w).max(); g = 10 ** ((target - (-.691 + 10 * np.log10(m + 1e-12))) / 20); return s.limit(x * g, ceil)
def write(path, x, q):
    import soundfile as sf
    with tempfile.NamedTemporaryFile(suffix='.wav') as f: sf.write(f.name, x, SR, subtype='FLOAT'); subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f.name, '-map_metadata', '-1', '-bitexact', '-c:a', 'libvorbis', '-q:a', str(q), path], check=True)
def job(a):
    name, i = a; fn, n, lev, kind = E[name]; s.seed(abs(hash_(name)) + i * 977); x = np.asarray(fn(i), dtype=float); 
    x = hp(x - x.mean(0), 22, 1)
    if kind != 'l':                          # cut silence at the end
        m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); k = np.nonzero(m > m.max() * .0012)[0][-1] + 1; x = fades(x[:k], .0004, .02)
    x = level(x, lev + (3 if kind == 'l' else 0)); f = f'{name}_{i}' if n > 1 else name; write(os.path.join(OUT, 'Loops' if kind == 'l' else 'Fx', f + '.ogg'), x, 1 if kind != 's' else 2); return f, len(x) / SR, float(np.abs(x).max()), x.ndim
def hash_(t):
    h = 7
    for c in t: h = (h * 31 + ord(c)) & 0x7fffffff
    return h
if __name__ == '__main__':
    [os.makedirs(os.path.join(OUT, k), exist_ok=True) for k in ('Fx', 'Loops')]; want = sys.argv[1:]; jobs = [(k, i) for k, v in E.items() for i in range(v[1]) if not want or k in want]
    with Pool(10) as p: r = p.map(job, jobs, chunksize=1)
    for f, d, pk, nd in r: print(f'{f:18s} {d:6.2f}s peak {pk:.2f} {"mono" if nd == 1 else "stereo"}')
