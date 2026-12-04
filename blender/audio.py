"""Synthesises the music, and simple stand-ins for any sound effect that is missing. sfx.py records the real ones.
Run:  uv run --with numpy --with scipy python blender/audio.py"""
import glob, os, math, wave
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'game', 'Assets', 'Resources', 'Audio')
os.makedirs(OUT, exist_ok=True)
rg = np.random.default_rng(5)


def T(d): return np.arange(int(d * SR)) / SR
def noise(d): return rg.uniform(-1, 1, int(d * SR))
def env(n, a=.005, d=.2, p=2.0):
    t = np.arange(n) / SR
    return np.clip(t / a, 0, 1) * np.exp(-np.maximum(t - a, 0) / d * p)
def filt(x, lo=None, hi=None, o=2):
    if lo and hi: s = butter(o, [lo, hi], 'band', fs=SR, output='sos')
    elif lo: s = butter(o, lo, 'high', fs=SR, output='sos')
    else: s = butter(o, hi, 'low', fs=SR, output='sos')
    return sosfilt(s, x)
def sweep(f0, f1, d, shape=1.0):
    t = T(d); f = f0 + (f1 - f0) * (t / d) ** shape
    return np.cumsum(f) / SR * 2 * np.pi
def sine(f0, d, f1=None, shape=1.0): return np.sin(sweep(f0, f1 or f0, d, shape))
def tri(ph): return 2 / np.pi * np.arcsin(np.sin(ph))
def saw(ph): return 2 * ((ph / (2 * np.pi)) % 1) - 1
def mix(*p):
    n = max(int(o * SR) + len(x) for o, x in p); y = np.zeros(n)
    for o, x in p: y[int(o * SR):int(o * SR) + len(x)] += x
    return y
def hit(f, d, dec, f1=None, a=.003, kind=np.sin):
    ph = sweep(f, f1 or f, d, .5); return kind(ph) * env(len(ph), a, dec)
def bell(f, d=.9, g=1.0):
    return g * sum(hit(f * m, d, d * k * .5) * a for m, a, k in ((1, 1, 1), (2.01, .45, .6), (3.02, .22, .4), (5.4, .1, .2)))
def wood(f, d=.3, g=1.0): return g * (hit(f, d, .07) + .5 * hit(f * 2.7, d, .03) + .25 * filt(noise(d), 1000, 5000) * env(int(d * SR), .001, .012))
def reverb(x, sec=1.2, wet=.25, hi=4500):
    ir = filt(noise(sec), None, hi) * np.exp(-T(sec) * 5 / sec); ir /= np.sqrt((ir ** 2).sum())
    return mix((0, x), (0, fftconvolve(x, ir) * wet))
def save(name, x, peak=.85, fade=.01):
    if not name.startswith('music') and glob.glob(f'{OUT}/{name}.wav') + glob.glob(f'{OUT}/{name}_[0-9].wav'): return
    x = np.atleast_2d(x); x = x / (np.abs(x).max() + 1e-9) * peak
    if fade: n = int(fade * SR); x[:, -n:] *= np.linspace(1, 0, n)
    d = (np.clip(x, -1, 1) * 32767).astype('<i2').T
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w: w.setnchannels(d.shape[1]); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())


def N(n): return 440 * 2 ** ((n - 69) / 12)
def arp(notes, gap=.08, f=bell, d=.9): return mix(*[(i * gap, f(N(n), d)) for i, n in enumerate(notes)])


def sfx():
    E = lambda d, a, k: env(int(d * SR), a, k)
    save('pop', mix((0, hit(180, .2, .07, 620)), (0, .35 * filt(noise(.16), 500, 4000) * E(.16, .002, .05)), (.02, .5 * hit(95, .15, .05, 60))), .75)
    save('tug', mix((0, .7 * filt(noise(.16), 300, 1800) * E(.16, .02, .06)), (0, .5 * hit(120, .16, .06, 170))), .5)
    save('pick', mix((0, hit(520, .12, .04, 840)), (.0, .2 * filt(noise(.08), 1500, 6000) * E(.08, .002, .02))), .5)
    save('suck', hit(300, .11, .05, 1100, .01), .4)
    save('stab', mix((0, .9 * filt(noise(.28), 200, 2200) * E(.28, .003, .07)), (0, hit(110, .2, .06, 55)), (.0, .18 * hit(2400, .2, .05))), .7)
    save('rake', filt(noise(.34), 900, 5000) * E(.34, .05, .13) * (.6 + .4 * np.sin(T(.34) * 2 * np.pi * 58)), .55)
    save('coin', mix((0, bell(1568, .35, .6)), (.06, bell(2093, .5))), .5)
    save('sell', reverb(mix(*[(i * .045, bell(N(n), .5, .7)) for i, n in enumerate((79, 83, 86, 91))], (0, .4 * wood(240))), .8, .2), .62)
    save('buy', mix((0, wood(420, .2)), (.08, bell(1318, .5)), (.15, bell(1760, .6))), .6)
    save('upgrade', reverb(arp((72, 76, 79, 84), .055, d=.6), .8, .25), .65)
    save('deny', mix((0, hit(190, .12, .07, 170, kind=tri)), (.11, hit(140, .2, .09, 120, kind=tri))), .5)
    save('click', wood(760, .1), .4); save('hover', hit(900, .05, .015), .25); save('open', mix((0, wood(330, .15)), (.05, wood(500, .15))), .45); save('close', mix((0, wood(500, .15)), (.05, wood(330, .15))), .4)
    save('equip', mix((0, wood(300, .16)), (.04, .3 * filt(noise(.12), 800, 5000) * E(.12, .01, .04))), .45)
    for nm, hi, g in (('step', 1400, .42), ('step_stone', 3200, .4)): save(nm, filt(noise(.13), 140, hi) * E(.13, .006, .035) + .4 * hit(80, .13, .03, 60), g)
    save('jump', filt(noise(.18), 300, 1800) * E(.18, .04, .06) + .3 * hit(200, .18, .07, 340), .4); save('land', filt(noise(.22), 80, 900) * E(.22, .003, .05) + .8 * hit(85, .22, .06, 45), .6)
    save('splash', filt(noise(.9), 400, 6000) * E(.9, .01, .25) + .4 * filt(noise(.9), 100, 700) * E(.9, .01, .12), .7)
    save('throw', filt(noise(.28), 400, 2600) * np.sin(np.linspace(0, np.pi, int(.28 * SR))) ** 2, .45); save('whoosh', filt(noise(.16), 500, 2400) * np.sin(np.linspace(0, np.pi, int(.16 * SR))) ** 2, .4)
    b = filt(noise(1.5), 30, 700, 2) * E(1.5, .003, .42) * 1.4 + hit(95, 1.5, .34, 28) * 1.3 + .3 * filt(noise(1.5), 700, 5000) * E(1.5, .002, .12); save('boom', reverb(np.tanh(b * 1.6), 1.4, .3, 1500), .95)
    save('launch', np.tanh(2 * (hit(170, .35, .09, 55) + .6 * filt(noise(.35), 200, 2500) * E(.35, .002, .06))), .75)
    save('box', mix((0, wood(170, .3)), (.07, wood(210, .3)), (.12, wood(150, .3))), .65); save('lever', mix((0, wood(220, .2)), (.1, .5 * filt(noise(.3), 600, 3000) * E(.3, .02, .1)), (.34, wood(150, .3))), .6)
    save('chest', reverb(mix((0, .5 * hit(160, .4, .2, 260, kind=saw)), (.25, arp((76, 79, 83, 88), .07, d=.7))), 1, .25), .65)
    save('unlock', mix((0, wood(900, .1)), (.09, wood(700, .1)), (.2, wood(260, .3)), (.26, arp((72, 79), .08, d=.6))), .65)
    creak = saw(sweep(62, 96, 1.6)) * (.5 + .5 * np.sin(T(1.6) * 2 * np.pi * 9) ** 8); save('gate', reverb(mix((0, wood(700, .1)), (.12, .35 * filt(creak, 200, 1500) * np.sin(np.linspace(0, np.pi, len(creak)))), (1.5, 1.2 * wood(90, .5))), 1.2, .3), .75)
    save('field', reverb(mix(*[(o, bell(N(n), 1.5)) for o, n in ((0, 67), (.11, 72), (.22, 76), (.33, 79), (.33, 84), (.55, 88))]), 1.8, .35), .8)
    save('goal', arp((79, 84), .07, d=.5), .45); save('ach', reverb(arp((84, 88, 91, 96), .06, d=.8), 1, .3), .55)
    save('stone', reverb(sum(hit(f, 2.6, 1.3, f * 1.01, .15, tri) for f in (98, 147, 196, 247, 392)) + .5 * mix((.4, bell(784, 2)), (.6, bell(988, 2))), 2.4, .5), .8)
    save('portal', reverb(sum(np.sin(sweep(f, f * 3, 1.5, 2)) for f in (110, 165, 221)) * np.sin(np.linspace(0, np.pi, int(1.5 * SR))) + .4 * filt(noise(1.5), 500, 4000) * np.linspace(0, 1, int(1.5 * SR)) ** 2, 1.6, .4), .7)
    save('vision', reverb(sum(np.sin(sweep(f, f * 1.5, .8, .5)) for f in (440, 554, 659)) * E(.8, .08, .35), 1, .3), .5)
    save('elevator', reverb(mix((0, wood(130, .4)), (.1, .5 * filt(noise(1.7), 60, 420) * np.sin(np.linspace(0, np.pi, int(1.7 * SR)))), (.1, .2 * tri(sweep(70, 110, 1.7)) * np.sin(np.linspace(0, np.pi, int(1.7 * SR)))), (1.7, wood(110, .4))), 1, .25), .7)
    save('drink', mix(*[(i * .17, hit(230 + i * 35, .15, .06, 420 + i * 40, .02)) for i in range(4)], (.8, .7 * bell(1046, .8))), .6)
    save('target', mix((0, wood(520, .3)), (.05, arp((84, 91), .07, d=.8))), .7); save('catch', reverb(mix((0, hit(300, .16, .06, 900)), (.08, arp((76, 81, 88), .06, d=.7))), .8, .25), .7)
    save('bonk', mix((0, 1.3 * wood(260, .3)), (.05, .5 * hit(420, .6, .25, 180))), .7); save('squeak', hit(900, .18, .09, 1500, .02), .45)
    save('fuse', filt(noise(1.1), 2500, 9000) * (.5 + .5 * rg.uniform(0, 1, int(1.1 * SR)) ** 6) * np.linspace(1, .4, int(1.1 * SR)) + .25 * hit(500, 1.1, .8, 900), .45)
    t = T(.95); v = saw(sweep(760, 1050, .95, .4) + 9 * np.sin(2 * np.pi * 11 * t)) * .5 + saw(sweep(765, 1040, .95, .4)) * .4; save('mandrake', reverb(filt(v, 700, 3600) * np.clip(t / .05, 0, 1) * np.clip((.95 - t) / .35, 0, 1), .7, .2), .5)
    sq = lambda f, d, f1=None: np.sign(np.sin(sweep(f, f1 or f, d))) * E(d, .004, d * .8) * .5
    save('robot_on', filt(mix(*[(i * .09, sq(f, .1)) for i, f in enumerate((330, 440, 660, 880))]), None, 3800), .45); save('robot_happy', filt(mix((0, sq(660, .09, 880)), (.1, sq(880, .16, 1180))), None, 3800), .4); save('robot_angry', filt(mix((0, sq(240, .16, 180)), (.17, sq(200, .3, 120))), None, 2600), .55)
    save('radio', filt(noise(.9), 900, 3000) * E(.9, .02, .5) * .5 + .4 * filt(np.sin(sweep(1200, 1200, .9)) * (np.sin(T(.9) * 2 * np.pi * 7) > 0), 600, 3000), .45); save('beacon', reverb(mix((0, bell(880, .8)), (.16, bell(1174, 1.0))), 1, .3), .6)
    d = 7.; t = T(d); dop = 1.25 - .5 / (1 + np.exp(-(t - 3.3) * 2.4)); ph = np.cumsum(88 * dop) / SR * 2 * np.pi; vol = 1 / (1 + ((t - 3.3) / .9) ** 2); save('plane', filt(saw(ph) + .7 * saw(ph * 1.5) + .5 * filt(noise(d), 100, 900), None, 1900) * vol, .7, .3)
    n = int(1.6 * SR); x = np.fft.irfft(np.fft.rfft(rg.uniform(-1, 1, n)) * np.interp(np.fft.rfftfreq(n, 1 / SR), [0, 90, 300, 900, 4000, 22050], [0, .7, .9, 1, .12, .02])); tt = np.arange(n) / SR; x = x / x.std() * .5 + .5 * saw(2 * np.pi * 110 * tt) + .35 * np.sin(2 * np.pi * 330 * tt); save('vacuum', x, .6, 0)


# ---- music: a lazy farm loop (marimba, plucked guitar, soft bass) and a hollow version for the cave ----
def pluck(f, d, bright=.5):
    n = int(SR / f); buf = rg.uniform(-1, 1, n); buf = filt(np.tile(buf, 3), None, 1500 + 5000 * bright)[n:2 * n]; out = np.zeros(int(d * SR)); L = len(out)
    i = 0
    while i < L: m = min(n, L - i); out[i:i + m] = buf[:m]; buf = .498 * (buf + np.roll(buf, 1)); i += n
    return out * np.clip((d - T(d)[:L]) / .05, 0, 1)
def marimba(f, d=.8): return hit(f, d, .22) + .35 * hit(f * 4, d, .06) + .1 * hit(f * 9.8, d, .02)
def pad(f, d): t = T(d); return sum(np.sin(2 * np.pi * f * (1 + k) * t + k * 2) for k in (-.0025, 0, .003)) * np.clip(t / .8, 0, 1) * np.clip((d - t) / 1.2, 0, 1)
def loop(parts, length):
    n = int(length * SR); y = np.zeros((2, n))
    for o, x, g, p in parts:
        s = int(o * SR) % n; idx = (s + np.arange(len(x))) % n; np.add.at(y[0], idx, x * g * math.cos((p + 1) * math.pi / 4)); np.add.at(y[1], idx, x * g * math.sin((p + 1) * math.pi / 4))
    ir = [filt(noise(1.8), None, 3800) * np.exp(-T(1.8) * 3.2) for _ in (0, 1)]
    for c in (0, 1): w = fftconvolve(np.concatenate([y[c], y[c]]), ir[c] / np.sqrt((ir[c] ** 2).sum()))[n:2 * n]; y[c] = y[c] + w * .16
    return y


def music():
    bpm = 92; b = 60 / bpm; bars = 32; P = []; r = np.random.default_rng(11)
    prog = [(48, (60, 64, 67, 71)), (45, (60, 64, 67, 69)), (53, (57, 60, 65, 69)), (55, (59, 62, 67, 71)), (48, (60, 64, 67, 74)), (52, (59, 64, 67, 71)), (53, (57, 60, 65, 72)), (55, (59, 62, 65, 67))]
    scale = [60, 62, 64, 67, 69, 72, 74, 76, 79, 81, 84]; motif = [(0, 7), (.75, 8), (1.5, 7), (2, 5), (3, 6), (4, 4), (5.5, 5), (6, 7)]
    for k in range(bars):
        root, ch = prog[k % 8]; t0 = k * 4 * b; sec = k // 8
        P += [(t0, pluck(N(root - 12), 2.2 * b, .05), .8, 0), (t0 + 2.5 * b, pluck(N(root - 12 + (7 if k % 2 else 0)), 1.3 * b, .05), .55, 0)]
        for i, (o, j) in enumerate(((0, 0), (.5, 2), (1, 1), (1.5, 3), (2, 2), (2.5, 1), (3, 3), (3.5, 2))):
            if sec != 2 or i % 2 == 0: P.append((t0 + (o + (.06 if i % 2 else 0)) * b, pluck(N(ch[j]), 1.6 * b, .35), .20 + .05 * (i % 4 == 0), -.35))
        for n in ch[:3]: P.append((t0, pad(N(n), 4.6 * b), .022, .2))
        if sec in (1, 3) or k % 8 in (6, 7):
            for i in range(8):
                if r.random() < (.62 if i % 2 == 0 else .3): P.append((t0 + (i * .5 + (.06 if i % 2 else 0)) * b, marimba(N(min(scale, key=lambda q: abs(q - (ch[r.integers(4)] + 12)))), .9), .16, .4))
        if sec in (0, 1, 3) and k % 2 == 0:
            sh = (0, 0, -1, 1)[k // 2 % 4]
            for o, d in motif: P.append((t0 + (o + (.06 if o % 1 else 0)) * b, marimba(N(scale[max(0, min(10, d + sh))] + (12 if sec == 3 else 0)), 1.2), .24, .15))
        for i in range(8): P.append((t0 + (i * .5 + (.06 if i % 2 else 0)) * b, filt(noise(.07), 6000) * env(int(.07 * SR), .002, .02), .05 + .04 * (i % 2), .5))
        for o in (1, 3): P.append((t0 + o * b, wood(320, .2), .07, -.2))
    save('music_day', loop(P, bars * 4 * b), .8, 0)
    b = 60 / 66; P = []; prog = [(45, (57, 60, 64, 67)), (41, (53, 57, 60, 64)), (43, (55, 59, 62, 64)), (40, (52, 55, 59, 62))]; sc = [69, 72, 74, 76, 79, 81, 84]
    for k in range(16):
        root, ch = prog[k % 4]; t0 = k * 4 * b; P.append((t0, pluck(N(root - 12), 4 * b, .02), .7, 0))
        for n in ch: P.append((t0, pad(N(n), 5.2 * b), .05, (n % 3 - 1) * .5))
        for i in range(8):
            if r.random() < .34: P.append((t0 + i * .5 * b, bell(N(sc[r.integers(7)]), 2.4), .07, r.uniform(-.7, .7)))
    save('music_cave', loop(P, 64 * b), .7, 0)


def ambience():
    n = 20 * SR; f = np.fft.rfftfreq(n, 1 / SR); t = np.arange(n) / SR
    def bed(pts): s = np.interp(f, *pts) * np.exp(2j * np.pi * rg.random(len(f))); x = np.fft.irfft(s, n); return x / np.abs(x).max()
    y = np.stack([bed(([0, 60, 300, 1200, 5000, 22050], [0, 1, .5, .1, .03, 0])) * (.75 + .25 * np.sin(2 * np.pi * t / 20 * 2 + c)) * .5 for c in (0, 1)])
    for _ in range(34):      # birds
        o, p, f0 = rg.integers(n), rg.uniform(0, 1), rg.uniform(2400, 4600)
        for k in range(rg.integers(2, 6)):
            d = rg.uniform(.05, .12); x = np.sin(sweep(f0, f0 * rg.uniform(.75, 1.35), d)) * np.sin(np.linspace(0, np.pi, int(d * SR))) * rg.uniform(.03, .1); idx = (o + int(k * .14 * SR) + np.arange(len(x))) % n; y[0][idx] += x * (1 - p); y[1][idx] += x * p
    save('amb_day', y, .55, 0)
    y = np.stack([bed(([0, 40, 120, 500, 22050], [0, 1, .4, .05, 0])) * .6 for _ in (0, 1)])
    for _ in range(16):      # drips
        o, p, f0 = rg.integers(n), rg.uniform(0, 1), rg.uniform(900, 2000); x = reverb(hit(f0, .2, .05, f0 * 1.5), 1.5, .8) * rg.uniform(.05, .16); idx = (o + np.arange(len(x))) % n; y[0][idx] += x * (1 - p); y[1][idx] += x * p
    save('amb_cave', y, .5, 0)


sfx(); ambience(); music(); print('audio', len(os.listdir(OUT)))
