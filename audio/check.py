"""Numbers and pictures: peaks, DC, loudness, loop seams, spectrogram sheets in build/audio/look. check.py [filter]"""
import sys, os, glob, json, subprocess
import numpy as np, soundfile as sf
import synth as s
H = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(H, '..', 'game', 'Assets', 'Resources', 'Audio'); L = os.path.join(H, '..', 'build', 'audio', 'look'); os.makedirs(L, exist_ok=True)
flt = sys.argv[1] if len(sys.argv) > 1 else ''; bad = 0; SR = s.SR
sheet = {e['name']: e for e in json.load(open(os.path.join(A, 'Music', 'pieces.json')))['pieces']}
def click(x, i, w=2205):
    """Size of the biggest sample-to-sample second difference at i against its surroundings."""
    d = np.abs(np.diff(x, 2, axis=0)).max(1) if x.ndim == 2 else np.abs(np.diff(x, 2)); a = d[max(0, i - 60):i + 60].max(); b = np.percentile(d[max(0, i - w):i + w], 99.5) + 1e-6; return a / b
def level(x, i, w): return 10 * np.log10((x[max(0, i):i + w] ** 2).mean() + 1e-12)
def picture(x, path, w, h):
    """Spectrogram, 40 Hz to 16 kHz on a log scale, 80 dB, low notes at the bottom."""
    import zlib, struct
    N = 4096 if len(x) > 40000 else 1024; hop = max(1, (len(x)) // w); pad = np.concatenate([np.zeros(N // 2), x, np.zeros(N)]); win = np.hanning(N); S = np.array([np.abs(np.fft.rfft(pad[i * hop:i * hop + N] * win)) for i in range(w)]).T; f = np.geomspace(40, 16000, h); b = f / SR * N; i = b.astype(int); k = (b - i)[:, None]; S = S[i] * (1 - k) + S[i + 1] * k
    d = np.clip((20 * np.log10(S / S.max() + 1e-9) + 80) / 80, 0, 1)[::-1]; rgb = np.stack([np.clip(d * 2.2 - .5, 0, 1), np.clip(d * 1.6 - .35, 0, 1) ** 1.6, np.clip(np.where(d < .5, d * 1.5, 1.4 - d), 0, 1)], 2); raw = b''.join(b'\0' + r.tobytes() for r in (rgb * 255).astype(np.uint8)); c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0)) + c(b'IDAT', zlib.compress(raw, 6)) + c(b'IEND', b''))
for p in sorted(glob.glob(A + '/*/*.ogg')):
    n = os.path.basename(p)[:-4]; k = os.path.basename(os.path.dirname(p))
    if flt not in p: continue
    x, sr = sf.read(p); m = x if x.ndim == 1 else x.mean(1); pk = np.abs(x).max(); dc = abs(x.mean()); note = ''
    f = np.abs(np.fft.rfft(m * np.hanning(len(m)))) ** 2; fr = np.fft.rfftfreq(len(m), 1 / sr); cen = (f * fr).sum() / f.sum(); lo = f[fr < 40].sum() / f.sum()
    if k == 'Loops':
        o = SR; y = np.concatenate([x, np.zeros((len(x) - o,) + x.shape[1:])]); y[len(x) - o:] += x; j = len(x) - o // 2; mid = level(y, j - 11025, 22050); note = f'seam {mid - level(y, j - 2 * SR, SR):+.1f} dB vs before, {mid - level(y, j + SR, SR):+.1f} vs after'
    if k == 'Music' and not sheet[n[:-2]]['once']:
        N = int(round(sheet[n[:-2]]['seconds'] * SR)); y = np.concatenate([x[:N], x[:SR * 4]]); y[N:N + len(x) - N] += x[N:][:SR * 4]; note = f'seam click {click(y, N):.2f} (below 3 is inaudible), level {level(y, N - SR, SR):.1f} -> {level(y, N, SR):.1f} dB'
        if click(y, N) > 3: bad += 1; note += ' !!'
    if pk > .97 or dc > .003 or sr != SR: bad += 1; note += ' !! peak/dc/rate'
    print(f'{k:6s}{n:16s} {len(x) / sr:6.2f}s ch{1 if x.ndim == 1 else 2} peak {pk:.2f} dc {dc:.5f} {s.lufs(x):6.1f} LUFS centroid {cen:6.0f} Hz sub {lo:.2f} {note}')
    if k != 'Fx' or n.endswith('_0') or not n[-1].isdigit(): picture(m, os.path.join(L, f'{k}_{n}.png'), 900 if k == 'Music' else 300, 180)
print('problems:', bad)
