"""The score. One shanty in 6/8, told six ways as the sea goes down, plus the end. score.py [piece...] writes Resources/Audio/Music/*.ogg and pieces.json"""
import sys, os, json, time
import numpy as np
from multiprocessing import Pool
import synth as s
from synth import SR, mtof
from effects import write
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'game', 'Assets', 'Resources', 'Audio', 'Music')
TAIL = 4.0

# The tune, in eighths, as steps of a major scale (0 = tonic, 7 = octave; .5 = flat seventh or raised step). None = breath.
A1 = [(-3, 2), (-3, 1), (0, 2), (1, 1), (2, 3), (1, 2), (0, 1), (-2, 2), (0, 1), (3, 2), (2, 1), (1, 4), (None, 1), (-3, .5), (-2, .5)]
A2 = [(0, 2), (-1, 1), (-2, 2), (2, 1), (1, 2), (0, 1), (-2, 2), (-4, 1), (-3, 2), (-2, 1), (-1, 2), (1, 1), (0, 5), (None, 1)]
A3 = [(0, 2), (1, 1), (2, 2), (4, 1), (5, 2), (4, 1), (3, 2), (1, 1), (2, 2), (0, 1), (-1, 2), (1, 1), (0, 5), (None, 1)]
B1 = [(2, 3), (2, 2), (3, 1), (2, 2), (1, 1), (0, 3), (1, 2), (-1.5, 1), (3, 3), (0, 2), (-2, 1), (-4, 3)]
B2 = [(1, 2), (0, 1), (1, 2), (3, 1), (2, 3), (4, 3), (3, 2), (2, 1), (1, 2), (0, 1), (1, 4), (None, 1), (-3, 1)]
# chords, one per bar: (root step, quality)   the flat seventh in B is the wonky plank everybody trips over
CA1 = ['I', 'I', 'IV', 'V']; CA2 = ['vi', 'IV', 'V', 'I']; CB1 = ['vi', 'vi', 'bVII', 'IV']; CB2 = ['ii', 'iii', 'IVs', 'V']
CH = {'I': (0, [0, 4, 7]), 'ii': (2, [0, 3, 7]), 'iii': (4, [0, 3, 7]), 'IV': (5, [0, 4, 7]), 'IVs': (7, [0, 5, 7]), 'V': (7, [0, 4, 7, 10]), 'vi': (9, [0, 3, 7]), 'bVII': (10, [0, 4, 7]), 'i': (0, [0, 3, 7]), 'iv': (5, [0, 3, 7]), 'bVI': (8, [0, 4, 7]), 'bIII': (3, [0, 4, 7]), 'v': (7, [0, 3, 7]), 'II': (2, [0, 4, 7])}
MAJ = [0, 2, 4, 5, 7, 9, 11]; MIN = [0, 2, 3, 5, 7, 8, 10]; DOR = [0, 2, 3, 5, 7, 9, 10]; LYD = [0, 2, 4, 6, 7, 9, 11]
MINOR = {'I': 'i', 'IV': 'iv', 'V': 'v', 'vi': 'bVI', 'bVII': 'bVII', 'ii': 'v', 'iii': 'bIII', 'IVs': 'IVs'}
def step(d, scale, key):
    if d == -1.5: return key - 2 + (0 if scale[6] == 11 else 0)      # the flat seventh
    o, i = divmod(int(d), 7); return key + 12 * o + scale[i]
class Song:
    def __init__(self, name, bpm, bars, key, scale=MAJ, stems=3, human=.012, swing=.0, sd=1):
        self.name, self.e, self.bars, self.key, self.scale = name, 60 / bpm / 3, bars, key, scale; self.bar = self.e * 6; self.len = self.bar * bars; n = int((self.len + TAIL) * SR) + SR; self.dry = [np.zeros((n, 2)) for _ in range(stems)]; self.human, self.swing = human, swing; s.seed(sd); self.r = np.random.default_rng(sd * 13)
    def at(self, bar, eighth):
        k = eighth % 3; return (bar * 6 + eighth + (self.swing if 0 < k < 3 and k >= 1.5 else 0)) * self.e
    def put(self, stem, t, x, g=1.0, pan=0.0, exact=False):
        t = max(0, t + (0 if exact else self.r.normal(0, self.human))); i = int(t * SR); d = self.dry[stem]; m = min(len(d) - i, len(x))
        if m <= 0: return
        if x.ndim == 1: a = (pan + 1) * np.pi / 4; d[i:i + m, 0] += x[:m] * g * np.cos(a) * 1.2; d[i:i + m, 1] += x[:m] * g * np.sin(a) * 1.2
        else: d[i:i + m] += x[:m] * g
    def line(self, stem, bar, notes, fn, octave=0, g=1.0, pan=0.0, legato=.96, scale=None, stretch=1.0, dyn=None, orn=0.0):
        """Plays a line; fn(freq, seconds, velocity). Swells towards long and high notes; sometimes a grace note."""
        at = 0.0
        for d, L in notes:
            if d is not None:
                m = step(d, scale or self.scale, self.key) + 12 * octave; b = (at / 6) % 4; v = .52 + .1 * (at % 3 == 0) + .05 * (L >= 3) + .02 * d + .07 * np.sin(np.pi * b / 4) + self.r.normal(0, .035); v = float(np.clip(v if dyn is None else v * dyn, .15, 1)); t = (bar * 6 + at * stretch) * self.e
                if orn and L >= 2 and self.r.uniform() < orn: self.put(stem, t - .055, fn(mtof(m + (2 if (d % 7) not in (2, 6) else 1)), .1, v * .6), g * .7, pan)
                self.put(stem, t, fn(mtof(m), L * stretch * self.e * legato, v), g, pan)
            at += L
    def chord(self, name, base): r, q = CH[name]; r = (r + self.key) % 12; return [base + ((r - base) % 12) + i for i in q]
    def voiced(self, name, lo): 
        """Close voicing whose notes all sit in the octave above lo."""
        r, q = CH[name]; return sorted({lo + ((r + i + self.key - lo) % 12) for i in q})
    def bassnote(self, name, lo, fifth=False): r = CH[name][0]; return lo + ((r + self.key + (7 if fifth else 0) - lo) % 12)
    def master(self, rooms, target=-18, gains=None):
        """Room, EQ and one common gain; then the tail is cut to length and faded."""
        n = int(round(self.len * SR)); total = n + int(TAIL * SR); wet = []
        for d, (w, sec, dark, size) in zip(self.dry, rooms):
            y = s.verb(d, w, sec, dark, .014, size)[:total]; y = s.hp(y, 32, 2); y = s.peak(y, 260, .8, -1.5); wet.append(y * (gains[len(wet)] if gains else 1))
        mixd = sum(wet); g = 10 ** ((target - s.lufs(mixd[:n])) / 20); f = np.ones(total); k = int(1.4 * SR); f[-k:] = np.cos(np.linspace(0, np.pi / 2, k)) ** 2; pk = np.abs(mixd * g).max(); return [s.limit(y * g, .8) * f[:, None] for y in wet], pk
FORM = [(A1, CA1), (A2, CA2), (A1, CA1), (A3, CA2), (B1, CB1), (B2, CB2), (A1, CA1), (A3, CA2)]    # 32 bars

def oompah(S, stem, bar, ch, tub=.8, strum=.45, lo=38, hi=57, instr=None, pan=-.25):
    """Tuba on the beats, plucked chord on the offs, each string a few ms after the last."""
    S.put(stem, S.at(bar, 0), s.tuba(mtof(S.bassnote(ch, lo)), S.e * 2.1, .72), tub, .1); S.put(stem, S.at(bar, 3), s.tuba(mtof(S.bassnote(ch, lo - 5 if S.bassnote(ch, lo, True) > lo + 9 else lo, True)), S.e * 1.8, .55), tub * .85, .1)
    v = S.voiced(ch, hi)
    for k, (e, g) in enumerate(((1, .5), (2, .8), (4, .5), (5, .85))):
        for j, m in enumerate(v if k % 2 else v[::-1]): S.put(stem, S.at(bar, e) + j * .011, (instr or (lambda f, v_: s.pluck(f, .75, v_, .42, .990)))(mtof(m), .6 * g + S.r.uniform(-.06, .06)), strum * g, pan + .08 * j)
def brushes(S, stem, bar, g=.5, full=True):
    S.put(stem, S.at(bar, 0), s.kick(.6, 54, .2), g * .9)
    for e in range(6):
        if e % 3 == 0: S.put(stem, S.at(bar, e), s.brush(.5, .16, 700, 5000, True), g * .8, -.2)
        else: S.put(stem, S.at(bar, e), s.shaker(.3 if e % 3 == 1 else .42), g * .6, .35)
    if full: S.put(stem, S.at(bar, 3), s.brush(.75, .1, 900, 7500), g, .1)
def glockline(S, stem, bar, tune, g, octv=1, pan=.35, every=1):
    S.line(stem, bar, [(d if (i % every == 0) else None, L) for i, (d, L) in enumerate(tune)], lambda f, L, v: s.glock(f, 1.7, v * .6), octv, g, pan)
def pad(S, stem, bar, ch, bars=1, g=.25, lo=50, fn=None): 
    for j, m in enumerate(S.voiced(ch, lo)): S.put(stem, S.at(bar, 0) - .06, (fn or (lambda f, L: s.reed(f, L, .4, 7, .006, True)))(mtof(m), S.bar * bars + .25), g, -.5 + .5 * j)

def rooftops():
    S = Song('rooftops', 84, 36, 62, MAJ, 3, .011, .14, 3)
    for b in range(4): oompah(S, 0, b, ['I', 'IV', 'I', 'V'][b], .75, .5)
    for i, (t, c) in enumerate(FORM):
        b0 = 4 + i * 4
        for j, ch in enumerate(c): 
            oompah(S, 0, b0 + j, ch, .78, .46); brushes(S, 2, b0 + j, .42, i % 2 == 1)
            if i in (4, 5): pad(S, 0, b0 + j, ch, 1, .16, 55)
        S.line(1, b0, t, lambda f, L, v: s.reed(f, L, v), 1, .62, -.1, .93, orn=.35)
        if i in (3, 5, 7): S.line(1, b0, [(None if d is None else d - 2, L) for d, L in t], lambda f, L, v: s.reed(f, L, v * .6, 4), 1, .4, .3, .9)
        if i in (2, 3, 6, 7): glockline(S, 2, b0, t, .34, 2)
        if i in (0, 1, 4, 5):
            for j, ch in enumerate(c):
                v = S.voiced(ch, 69); 
                for k, e in enumerate((0, 1, 2, 3, 4, 5)): S.put(2, S.at(b0 + j, e), s.mandolin(mtof(v[(k * 2 + j) % len(v)] + (12 if k == 4 else 0)), .5, .4 + .1 * (k % 3 == 0)), .3, .4)
    for b in range(4): brushes(S, 2, b, .32, False)
    return S, [(.24, 1.3, .5, 1), (.26, 1.5, .4, 1), (.24, 1.3, .3, 1)]

def streets():
    S = Song('streets', 100, 40, 67, MAJ, 3, .010, .16, 5)
    pz = lambda f, v: s.pizz(f, .6, v)
    for i, (t, c) in enumerate([(None, ['I', 'bVII', 'IV', 'I'])] + FORM + [(None, ['vi', 'IV', 'IVs', 'V'])]):
        b0 = i * 4
        for j, ch in enumerate(c):
            b = b0 + j; lo = S.bassnote(ch, 43); S.put(0, S.at(b, 0), s.pizz(mtof(lo - 12 if lo > 48 else lo), 1.0, .85), .95, -.1); S.put(0, S.at(b, 3), s.pizz(mtof(S.bassnote(ch, 43, True)), .8, .6), .8, -.1); v = S.voiced(ch, 62)
            for k, e in enumerate((1, 2, 4, 5)):
                for q, m in enumerate(v): S.put(0, S.at(b, e) + q * .006, s.pizz(mtof(m), .6, .45 + .12 * (k % 2)), .4, .1 + .12 * q)
            if i % 2 == 1: S.put(0, S.at(b, 5.5), s.marimba(mtof(v[-1]), .7, .4), .3, .5)
            S.put(2, S.at(b, 0), s.kick(.45, 60, .14), .4); S.put(2, S.at(b, 3), s.block(720, .5), .28, .4); S.put(2, S.at(b, 5), s.block(980, .4), .22, .45)
            for e in range(6): S.put(2, S.at(b, e), s.shaker(.42 if e % 3 == 0 else .28), .34, -.4)
            if i in (3, 4, 7, 8): pad(S, 2, b, ch, 1, .17, 55)
        if t is None: 
            for k, d in enumerate((4, 2, 0, 1, 2, 4, 7, 4)): S.put(1, S.at(b0 + k // 2, (k % 2) * 3), s.glock(mtof(step(d, MAJ, S.key) + 12), 1.8, .45), .4, .3)
            continue
        if i in (1, 2, 5, 6): S.line(1, b0, t, lambda f, L, v: s.mandolin(f, max(.35, L * 1.3), v * .9), 0, .72, .15, orn=.3); glockline(S, 1, b0, t, .3, 2, .4, 2)
        else: S.line(1, b0, t, lambda f, L, v: s.reed(f, L, v * .9, 4), 0, .56, -.15, .82, orn=.25); S.line(1, b0, t, lambda f, L, v: s.marimba(f, .8, v * .8), 1, .4, .4)
        if i in (5, 6): S.line(2, b0, [(None if d is None else d + 2, L) for d, L in t], lambda f, L, v: s.bowed(f, L, v * .8, .06), 0, .3, -.5)
    return S, [(.22, 1.1, .35, .8), (.26, 1.3, .3, .9), (.24, 1.2, .3, .9)]

def harbour():
    S = Song('harbour', 72, 32, 65, MAJ, 3, .013, .1, 7)      # in F, like the hand pump
    for i, (t, c) in enumerate(FORM):
        b0 = i * 4
        for j, ch in enumerate(c):
            b = b0 + j; lo = S.bassnote(ch, 36); S.put(0, S.at(b, 0), s.bowed(mtof(lo), S.bar * 1.02, .62, .1, 4.6, 7), .62, -.3); S.put(0, S.at(b, 0), s.tuba(mtof(lo), S.e * 2.6, .6), .5, .15); v = S.voiced(ch, 57); seq = [0, 1, 2, 1, 2, 0]
            for e in range(6): S.put(0, S.at(b, e), s.marimba(mtof(v[seq[e] % len(v)]), 1.1, .5 + .15 * (e % 3 == 0)), .5, .3 - .1 * e); 
            if b % 2 == 0: S.put(0, S.at(b, 4), s.kalimba(mtof(v[1] + 24), 1.6, .4), .28, .6)
            S.put(2, S.at(b, 0), s.drum(.6, 74, .3, .2), .5); S.put(2, S.at(b, 3), s.drum(.35, 110, .2, .3), .4, .2); S.put(2, S.at(b, 4.5 if b % 4 != 3 else 4), s.drum(.3, 140, .14, .3), .35, .3)
            for e in range(6): S.put(2, S.at(b, e), s.brush(.3 + .15 * (e % 3 == 0), .07, 2500, 9000), .3, -.4 + .1 * e)
            pad(S, 2, b, ch, 1, .2, 60, lambda f, L: s.bowed(f, L, .5, .35, 4.8, 9, .4))
        def trem(f, L, v):
            """Mandolin tremolo, hand speeding up as the note goes on."""
            if L < .5: return s.mandolin(f, L * 1.5, v)
            y = np.zeros(int((L + .3) * SR)); at = 0.0
            while at < L * .92: x = s.mandolin(f, .32, v * (.62 + .3 * np.sin(np.pi * at / L)) * S.r.uniform(.85, 1.1)); k = int(at * SR); m = min(len(y) - k, len(x)); y[k:k + m] += x[:m]; at += S.r.uniform(.082, .098)
            return y
        if i % 4 < 2: S.line(1, b0, t, trem, 0, .7, .15)
        else: S.line(1, b0, t, lambda f, L, v: s.reed(f, L, v), 0, .6, -.15, .97, orn=.3)
        if i in (3, 5, 7): S.line(1, b0, [(None if d is None else d - 5, L) for d, L in t], lambda f, L, v: s.bowed(f, L, v * .8, .08), 0, .36, -.45)
        if i in (4, 5): glockline(S, 2, b0, t, .3, 1, .5)
    return S, [(.3, 2.0, .5, 1.5), (.3, 2.0, .4, 1.5), (.32, 2.0, .4, 1.5)]

def fleet():
    S = Song('fleet', 58, 24, 59, MIN, 3, .016, .06, 9); m = MINOR
    for i, (t, c) in enumerate([FORM[0], FORM[1], FORM[4], FORM[5], FORM[2], FORM[1]]):
        b0 = i * 4
        for j, ch0 in enumerate(c):
            ch = m[ch0]; b = b0 + j; lo = S.bassnote(ch, 35); S.put(0, S.at(b, 0), s.bowed(mtof(lo), S.bar * 1.04, .7, .3, 4.2, 8, .5), .6, -.2); v = S.voiced(ch, 50)
            for q, n in enumerate(v): S.put(0, S.at(b, 0) - .1, s.choir(mtof(n), S.bar + .7, .42, 'u', 3, .7, .9, 'o' if b % 2 else None), .42)
            S.put(0, S.at(b, 0), s.kick(.6, 42, .5), .45); S.put(0, S.at(b, .75), s.kick(.4, 42, .4), .34)
            for k, e in enumerate((1, 2, 4, 5)): S.put(2, S.at(b, e), s.pluck(mtof(v[(k + j) % len(v)] + 12), 2.2, .5, .5, .9965), .42, (-1) ** k * .4)
            if b % 4 == 0: S.put(2, S.at(b, 0), s.bell(mtof(S.key + 12), 5, .5), .4, .5)
            if b % 4 == 2: S.put(2, S.at(b, 3), s.bell(mtof(S.key + 7), 4.5, .35), .3, -.4)
            S.put(2, S.at(b, 3), s.brush(.5, .4, 500, 3500, True), .3, .2)
        S.line(1, b0, t, lambda f, L, v: s.reed(f, L, v * .95, 9, .02), 0 if i in (2, 3) else 1, .62, -.05, .98, orn=.4)
        if i in (3, 4, 5): S.line(1, b0, [(None if d is None else d - 2, L) for d, L in t], lambda f, L, v: s.bowed(f, L, v * .7, .12, 5, 12), 0, .32, .45)
    return S, [(.4, 2.8, .6, 2), (.36, 2.6, .5, 2), (.4, 2.8, .4, 2)]

def trench():
    S = Song('trench', 46, 20, 62, LYD, 3, .02, .0, 11)
    prog = ['i', 'i', 'i', 'bIII', 'iv', 'bVI', 'IVs', 'v', 'bVI', 'bVI', 'iv', 'iv', 'v', 'v', 'i', 'i', 'i', 'i', 'bVI', 'bVI']
    for b, ch in enumerate(prog):
        lo = S.bassnote(ch, 26); n = int((S.bar + 1.6) * SR); t = np.arange(n) / SR; f = mtof(lo); sub = (np.sin(2 * np.pi * f * t) + .5 * np.sin(4 * np.pi * f * t + .4 * np.sin(2 * np.pi * .3 * t)) + .2 * np.sin(6 * np.pi * f * t)) * s.adsr(n, 1.4, .5, .9, 1.6); S.put(0, S.at(b, 0) - .2, sub, .3); v = S.voiced(ch, 50)
        for q, m in enumerate(v): S.put(0, S.at(b, 0) - .3, s.choir(mtof(m), S.bar + 1.6, .42, 'u', 3, 1.3, 1.5, 'o' if b % 4 == 2 else 'm'), .5)
        if b % 2 == 0: S.put(0, S.at(b, 0), s.glass(mtof(v[1] + 24), S.bar * 1.5, .35, .9, 1.6), .3, .5)
        v2 = S.voiced(ch, 74)
        for e in (0, 2, 3, 5): 
            if S.r.uniform() < .7: S.put(2, S.at(b, e) + S.r.uniform(0, .05), s.kalimba(mtof(v2[S.r.integers(0, len(v2))] + 12 * S.r.integers(0, 2)), 2.2, .4), .36, S.r.uniform(-.8, .8))
        if b % 4 == 1: S.put(2, S.at(b, 1), s.whale(S.r.choice([110, 146.8, 98]), S.r.choice([220, 293.7, 261.6]), 4.2, .6, 1.3), .42, -.5)
        if b % 4 == 3: S.put(2, S.at(b, 2), s.whale(293.7, 146.8, 3.6, .5, .8), .36, .55)
        if b % 2 == 0: S.put(2, S.at(b, 0), s.drum(.6, 44, .9, .06), .5)
    # half the tune at half speed, in the minor, by a wine glass
    for k, (t, at) in enumerate(((A1, 0), (A2, 4 * 2))): S.line(1, at + (0 if k == 0 else 0), t, lambda f, L, v: s.glass(f, L + .7, v), 1, .6, -.1, 1.0, MIN, 2.0)
    S.line(1, 16, A1[:7], lambda f, L, v: s.glass(f, L + .9, v), 1, .55, .1, 1.0, MIN, 2.0)
    S.line(1, 8, A2, lambda f, L, v: s.choir(f, L + .5, v * .7, 'a', 4, .3, .6), 0, .42, 0, 1.0, MIN, 2.0)
    return S, [(.5, 4.0, .6, 3), (.55, 4.2, .4, 3), (.55, 4.2, .4, 3)]

def tide():
    S = Song('tide', 116, 48, 62, MIN, 2, .008, .06, 13); bars = [MINOR[c] for c in CA1 + CA2 + CB1 + CB2 for _ in range(2)] + ['i', 'bVI', 'bVII', 'V'] + CA1 + CA2 + ['i', 'bVI', 'bVII', 'v']
    for b, ch in enumerate(bars[:48]):
        lo = S.bassnote(ch, 38); v = S.voiced(ch, 57)
        for e in range(6): 
            S.put(0, S.at(b, e), s.bowed(mtof(v[(e * 2) % len(v)] if e % 3 else lo + 12), S.e * .8, .75 if e % 3 == 0 else .5, .012, 5, 3, .05), .5, -.35)
        S.put(0, S.at(b, 0), s.tuba(mtof(lo), S.e * 2, .85), .75, .15); S.put(0, S.at(b, 3), s.tuba(mtof(lo + (7 if b % 2 else 0)), S.e * 1.4, .7), .6, .15); S.put(0, S.at(b, 0), s.drum(.9, 58, .4), .75); S.put(0, S.at(b, 3), s.drum(.65, 80, .3), .55, -.2); S.put(0, S.at(b, 5), s.drum(.45, 120, .2), .45, .3)
        for e in range(6): S.put(0, S.at(b, e), s.shaker(.5 if e % 3 == 0 else .3), .35, .4)
        if b % 2 == 0 and b >= 8:
            for m in S.voiced(ch, 57): S.put(1, S.at(b, 0) - .05, s.choir(mtof(m), S.bar * 2 + .3, .5, 'o' if b < 32 else 'a', 3, .3, .5), .42)
    S.line(1, 0, A1, lambda f, L, v: s.reed(f, L, v), 0, .5, -.1, .95, MIN, 2.0); S.line(1, 8, A2, lambda f, L, v: s.reed(f, L, v), 0, .55, -.1, .95, MIN, 2.0); S.line(1, 16, B1, lambda f, L, v: s.reed(f, L, v), 0, .55, -.1, .95, MIN, 2.0); S.line(1, 24, B2, lambda f, L, v: s.reed(f, L, v), 0, .55, -.1, .95, MIN, 2.0)
    S.line(1, 36, A1, lambda f, L, v: s.reed(f, L, v), 0, .6, -.1, .95, MAJ); S.line(1, 40, A3, lambda f, L, v: s.reed(f, L, v), 0, .6, -.1, .95, MAJ); S.line(1, 36, A1 + A3, lambda f, L, v: s.glock(f, 1.4, v * .7), 1, .4, .4, .95, MAJ)
    return S, [(.26, 1.8, .5, 1.6), (.32, 2.2, .4, 1.8)]

def heave():
    S = Song('heave', 60, 12, 62, MIN, 3, .01, 0, 15); pr = ['i', 'i', 'bVI', 'bVI', 'iv', 'iv', 'V', 'V', 'i', 'bIII', 'bVI', 'V']
    for b, ch in enumerate(pr):
        lo = S.bassnote(ch, 26); S.put(0, S.at(b, 0), s.drum(1, 46, .9, .3), .95); S.put(0, S.at(b, 3), s.drum(.6, 46, .7, .2), .7); S.put(0, S.at(b, 0), s.bowed(mtof(lo + 12), S.bar + .2, .8, .25, 4, 6, .4), .6, -.2); S.put(0, S.at(b, 5), s.drum(.35, 70, .4, .3), .5, .2)
        for e in range(12): S.put(1, S.at(b, e * .5), s.drum(.35 + .4 * (e % 6 == 0) + .02 * e, 92 if e % 2 else 70, .22, .5), .55, .5 * np.sin(e)); 
        for m in S.voiced(ch, 45): S.put(1, S.at(b, 0) - .1, s.bowed(mtof(m), S.bar + .3, .7, .2), .4, S.r.uniform(-.6, .6))
        for m in S.voiced(ch, 57): S.put(2, S.at(b, 0) - .1, s.choir(mtof(m), S.bar + .5, .7, 'o', 4, .35, .6, 'a'), .5)
        for e in (0, 3): S.put(2, S.at(b, e), s.tuba(mtof(lo + 12), S.e * 2.4, .9), .6)
        S.put(2, S.at(b, 3), s.bell(mtof(38), 3, .5), .25, .3) if b % 2 else None
    return S, [(.36, 2.8, .6, 2.4), (.34, 2.4, .5, 2.2), (.4, 2.8, .5, 2.4)]

def credits():
    """Starts with one bucket's worth of tune, ends with everybody."""
    S = Song('credits', 80, 58, 62, MAJ, 1, .012, .12, 17); w = lambda b: b
    S.line(0, 1, A1, lambda f, L, v: s.kalimba(f, 2, v), 1, .55, .1); S.line(0, 5, A2, lambda f, L, v: s.kalimba(f, 2, v), 1, .55, .1); S.line(0, 5, A2, lambda f, L, v: s.reed(f, L, v * .8), 0, .4, -.1)
    for b, ch in enumerate(CA1 + CA2): S.put(0, S.at(1 + b, 0), s.pluck(mtof(S.bassnote(ch, 43)), 2.6, .5, .4, .997), .6); pad(S, 0, 1 + b, ch, 1, .1 + .015 * b, 55)
    form = FORM + [FORM[4], FORM[5], (A1, CA1), (A3, CA2)]
    for i, (t, c) in enumerate(form):
        b0 = 9 + i * 4; big = i >= 6
        for j, ch in enumerate(c):
            b = b0 + j; oompah(S, 0, b, ch, .8, .44); 
            if i >= 1: brushes(S, 0, b, .4)
            if i >= 3 and i != 8:
                for q, m in enumerate(S.voiced(ch, 57) + ([S.bassnote(ch, 45)] if big else [])): S.put(0, S.at(b, 0) - .08, s.choir(mtof(m), S.bar + .45, .6 if big else .42, 'o', 4, .35, .6, 'a' if big else None), .4)
            if big: S.put(0, S.at(b, 0), s.drum(.7, 60, .45, .25), .5); S.put(0, S.at(b, 3), s.drum(.45, 90, .3, .3), .4, .2)
            if big and j % 2 == 0: S.put(0, S.at(b, 0), s.bell(mtof(S.voiced(ch, 74)[0]), 3, .4), .22, .5)
        if i != 4: S.line(0, b0, t, lambda f, L, v: s.reed(f, L, v), 1, .58, -.12, .94, orn=.3)
        if i in (4, 5): S.line(0, b0, t, lambda f, L, v: s.mandolin(f, max(.4, L * 1.2), v), 0, .6, .2)
        if i >= 6: S.line(0, b0, t, lambda f, L, v: s.choir(f, L + .12, v * 1.1, 'a', 6, .07, .2), 0, .62)
        if i in (2, 3) or i >= 10: glockline(S, 0, b0, t, .3, 2)
        if i in (1, 3, 5) or i >= 7: S.line(0, b0, [(None if d is None else d - 2, L) for d, L in t], lambda f, L, v: s.bowed(f, L, v * .8, .06), 1, .3, .45)
    for k, m in enumerate((50, 57, 62, 66, 69, 74)): S.put(0, S.at(57, 0) + k * .03, s.choir(mtof(m), S.bar * 1.1 + 2.2, .6, 'a', 5, .2, 2.4), .4); S.put(0, S.at(57, 0) + k * .09, s.glock(mtof(m + 24), 3, .5), .3, .3)
    S.put(0, S.at(57, 0), s.drum(.9, 52, .8), .7); S.put(0, S.at(57, 0), s.tuba(mtof(38), 2.6, .8), .8)
    return S, [(.32, 2.4, .45, 2)]

def title():
    S = Song('title', 84, 4, 62, MAJ, 1, .008, .1, 19)
    S.line(0, 0, [(-3, 2), (-3, 1), (0, 2), (1, 1), (2, 3), (4, 2), (2, 1), (1, 2), (-1.5, 1), (0, 5)], lambda f, L, v: s.reed(f, L, v), 1, .6, -.1, .94); S.line(0, 0, [(-3, 2), (-3, 1), (0, 2), (1, 1), (2, 3), (4, 2), (2, 1), (1, 2), (-1.5, 1), (0, 5)], lambda f, L, v: s.glock(f, 1.9, v * .6), 2, .3, .35)
    for b, ch in enumerate(('I', 'IV', 'bVII', 'I')): oompah(S, 0, b, ch, .8, .45) if b < 3 else [S.put(0, S.at(3, 0) + .02 * k, s.pluck(mtof(m), 3, .6, .5, .997), .5) for k, m in enumerate((50, 57, 62, 66, 69, 74))]
    S.put(0, S.at(3, 0), s.tuba(mtof(38), 1.8, .7), .8); return S, [(.3, 2.0, .4, 1.5)]

PIECES = {f.__name__: f for f in (rooftops, streets, harbour, fleet, trench, tide, heave, credits, title)}
GAINS = {'rooftops': (1, 1, 1.5), 'streets': (1, 1, 2.1), 'harbour': (1, 1.12, 1.6), 'fleet': (1, .95, 2.3), 'trench': (1, .95, 1.6), 'tide': (1, 1.05)}
def make(name):
    t0 = time.time(); S, rooms = PIECES[name](); stems, pk = S.master(rooms, -16.5 if name in ('credits', 'tide', 'heave') else -18, GAINS.get(name)); os.makedirs(OUT, exist_ok=True)
    for i, y in enumerate(stems): write(os.path.join(OUT, f'{name}_{"abc"[i]}.ogg'), y.mean(1) if i == 1 else y, 2)       # the tune is mono: half the memory in a browser, and the room of the bed is wide enough
    n = int(round(S.len * SR)); tot = sum(stems)[:n]; return dict(name=name, seconds=n / SR, stems=len(stems), once=name in ('credits', 'title')), f'{name:10s} {S.len:6.2f}s stems {len(stems)} mix {s.lufs(tot):.1f} LUFS peak {np.abs(tot).max():.2f} stems {[round(float(s.lufs(y[:n])), 1) for y in stems]} in {time.time() - t0:.0f}s'
if __name__ == '__main__':
    want = sys.argv[1:] or list(PIECES)
    with Pool(9) as p: r = p.map(make, want, chunksize=1)
    path = os.path.join(OUT, 'pieces.json'); old = {e['name']: e for e in json.load(open(path))['pieces']} if os.path.exists(path) else {}
    for e, line in r: old[e['name']] = e; print(line)
    json.dump({'pieces': [old[k] for k in PIECES if k in old]}, open(path, 'w'), indent=1)
