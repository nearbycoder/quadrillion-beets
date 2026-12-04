"""The island: heightfield, fields, props. Exports terrain tiles, splat, map and world data."""
import sys, os, math, random, json, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from beetlib import *

X0, X1, Z0, Z1 = -150, 330, -300, 150
W, H = X1 - X0 + 1, Z1 - Z0 + 1
xs, zs = np.arange(X0, X1 + 1, dtype=np.float32), np.arange(Z0, Z1 + 1, dtype=np.float32)
X, Z = np.meshgrid(xs, zs)
rng = random.Random(20)
nrg = np.random.default_rng(20)
CAVE = (0, -240)
GI = (240, 0)
D2R = math.pi / 180


def P(r, deg):
    return (r * math.cos(deg * D2R), r * math.sin(deg * D2R))


def sm(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def fbm(x, z, scale, seed=0, oct=4):
    """Cheap smooth value noise, about -1..1."""
    out, amp, tot = 0, 1, 0
    for o in range(oct):
        g = np.random.default_rng(seed * 31 + o).uniform(-1, 1, (64, 64)).astype(np.float32)
        u, v = x / scale * 2 ** o + 700.3, z / scale * 2 ** o + 700.7
        iu, iv = np.floor(u).astype(int), np.floor(v).astype(int)
        fu, fv = u - iu, v - iv
        fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
        a, b, c, d = g[iv % 64, iu % 64], g[iv % 64, (iu + 1) % 64], g[(iv + 1) % 64, iu % 64], g[(iv + 1) % 64, (iu + 1) % 64]
        out = out + amp * ((a * (1 - fu) + b * fu) * (1 - fv) + (c * (1 - fu) + d * fu) * fv)
        tot += amp
        amp *= .5
    return out / tot


def seg(x, z, a, b):
    """distance to segment, and 0..1 along it"""
    dx, dz = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz + 1e-9), 0, 1)
    return np.hypot(x - a[0] - t * dx, z - a[1] - t * dz), t


# ---- coast -------------------------------------------------------------
blobs = [(0, 0, 62), (-88, 0, 40), (-22, 76, 62), (84, 58, 66), (-66, -76, 62), (66, -74, 66), (GI[0], 0, 62), (GI[0] + 46, 0, 34), (GI[0] - 50, 0, 20)]


def coast(x, z):
    d = np.full(np.shape(x), 1e9, np.float32)
    k = 14.0
    for bx, bz, r in blobs:
        e = np.hypot(x - bx, z - bz) - r
        h = np.clip(.5 + .5 * (d - e) / k, 0, 1)
        d = d * (1 - h) + e * h - k * h * (1 - h)
    return d + fbm(x, z, 26, 3) * 6


# ---- barriers (cliff lines) ----------------------------------------------
GATES = {'Garden': 180, 'Meadow': 106, 'Maze': 38, 'Bluffs': -44, 'Terraces': -126}
SEPS = [150, 73, -3, -88, -160]
HR = 36
bar = []


def arc(c, r, a0, a1, step=6):
    n = max(1, int(abs(a1 - a0) * D2R * r / step))
    pts = [(c[0] + r * math.cos((a0 + (a1 - a0) * i / n) * D2R), c[1] + r * math.sin((a0 + (a1 - a0) * i / n) * D2R)) for i in range(n + 1)]
    bar.extend(zip(pts, pts[1:]))


gap = 4.1 / HR / D2R
ga = sorted(a % 360 for a in GATES.values())
for a, b in zip(ga, ga[1:] + [ga[0] + 360]):
    arc((0, 0), HR, a + gap, b - gap)
for s in SEPS:
    bar.append((P(HR, s), P(150, s)))
GC = (-84, 0)
arc(GC, 23, 11, 349)
gy = 23 * math.sin(11 * D2R)
for sgn in (1, -1):
    bar.append(((GC[0] + 23 * math.cos(11 * D2R), sgn * gy), (-HR + .3, sgn * 4.2)))
# secret patch: a cove in the west of the meadow
SC = P(104, 137)
arc(SC, 10.5, -32, 318 - 360 + 318 - 318 + 318)  # leaves a small gap facing the meadow
# behind the great gate
for a, b in (((289, 6.5), (303, 12)), ((289, -6.5), (303, -12)), ((303, 12), (309, 0)), ((303, -12), (309, 0)), ((289, 6.5), (291, 32)), ((289, -6.5), (291, -32))):
    bar.append((a, b))

BD = np.full(X.shape, 1e9, np.float32)
for a, b in bar:
    BD = np.minimum(BD, seg(X, Z, a, b)[0])

# ---- height ------------------------------------------------------------------
C = coast(X, Z)
inl = -C
h = np.where(inl < 0, np.maximum(-7, inl * .22), 2.8 * sm(0, 16, inl)) + 0
roll = sm(10, 34, inl)
h = h + roll * (fbm(X, Z, 46, 11) * 2.0 + .5)
Rr = np.hypot(X, Z)
A = (np.degrees(np.arctan2(Z, X)) + 360) % 360


def flat(cx, cz, r, y, soft=8):
    global h
    w = 1 - sm(r, r + soft, np.hypot(X - cx, Z - cz))
    h = h * (1 - w) + y * w


def ramp(a, b, width, ya, yb, soft=1.2):
    global h
    d, t = seg(X, Z, a, b)
    w = 1 - sm(width / 2, width / 2 + soft, d)
    h = h * (1 - w) + (ya + (yb - ya) * t) * w


flat(0, 0, 36, 3.0, 9)
flat(GC[0], 0, 22, 3.0, 5)
for a_, r_, y_ in ((143, 6.5, 1.5), (73, 6, 1.2), (-85, 6.5, 1.6), (-156, 6, 1.2), (160, 5, .8)):
    mx, mz = P(29.5, a_); h = h + y_ * np.exp(-((X - mx) ** 2 + (Z - mz) ** 2) / (r_ * .55) ** 2)
ramp((-62, 0), (-34, 0), 9, 3, 3)
MZ, MS = (66, 53), 24
w = 1 - sm(MS + 1, MS + 8, np.maximum(abs(X - MZ[0]), abs(Z - MZ[1])))
h = h * (1 - w) + 3.2 * w
# terraces climb outwards between two separators
da = (A - 236 + 180) % 360 - 180
tz = sm(0, 3, (36 - abs(da)) * D2R * Rr) * sm(44, 47, Rr)
step = sum(2.1 * sm(q, q + 1.0, Rr + fbm(X, Z, 20, 5) * 1.8) for q in (57, 70, 83, 96))
h = h + tz * (step * sm(4, 14, inl)) - tz * roll * fbm(X, Z, 46, 11) * 1.6
TA = -126
ramp(P(48, TA), P(104, TA), 4.6, 3.1, 11.6)
# the mine lift stands on a square shaft, lined up with the terrain grid
LX, LZ = -65.5, -90.5
flat(LX, LZ, 5, 11.6, 3)
# mesas on the bluffs
MES = [(P(70, -60), 13, 8.0), (P(98, -40), 16, 10.0), (P(104, -70), 12, 12.5)]
for (mx, mz), r, y in MES:
    w = 1 - sm(r, r + 1.6, np.hypot(X - mx, Z - mz) + fbm(X, Z, 9, 8) * 2)
    h = h * (1 - w) + (y + fbm(X, Z, 14, 9) * .5) * w
m0, m1, m2 = (q[0] for q in MES)
ramp((m0[0] - 24, m0[1] + 12), (m0[0] - 8, m0[1] + 4), 4.4, 3.4, 8.0)
ramp((m1[0] - 4, m1[1] + 30), (m1[0] - 1, m1[1] + 12), 4.4, 3.4, 10.0)
ramp((m1[0] + 3, m1[1] - 12), (m2[0] + 1, m2[1] + 9), 4.0, 10.0, 12.5)
# great gate island
flat(GI[0], 0, 46, 3.4, 12)
flat(GI[0] - 50, 0, 11, 3.4, 6)
w = sm(268, 277, X) * (1 - sm(22, 30, abs(Z))) * (X > 200) * sm(2, 8, inl)
h = h * (1 - w) + 6.4 * w
# cliffs sit on a low ridge so nothing shows through
h = h + 2.2 * (1 - sm(.6, 2.6, BD)) * sm(-6, 2, inl)
# cave
CR = np.hypot(X - CAVE[0], Z - CAVE[1]) + fbm(X, Z, 12, 14) * 2.5
cv = CR < 60
h = np.where(cv, -40 + fbm(X, Z, 14, 15) * .9 + np.maximum(0, CR - 39) * 2.2, h)
flat(CAVE[0], CAVE[1] - 30, 4, -40, 3)
h = h.astype(np.float32)


def hat(x, z):
    u, v = x - X0, z - Z0
    i, j = int(min(W - 2, max(0, math.floor(u)))), int(min(H - 2, max(0, math.floor(v))))
    fu, fv = u - i, v - j
    return float((h[j, i] * (1 - fu) + h[j, i + 1] * fu) * (1 - fv) + (h[j + 1, i] * (1 - fu) + h[j + 1, i + 1] * fu) * fv)


# ---- placements -----------------------------------------------------------------
items, excl, solid = [], [], []


def place(model, x, z, yaw=0, y=None, s=1.0, kind='', clear=0, block=0, pitch=0, roll=0, dy=0, **kw):
    items.append(dict(m=model, x=round(x, 3), y=round((hat(x, z) if y is None else y) + dy, 3), z=round(z, 3), yaw=round(yaw, 1), pitch=round(pitch, 1), roll=round(roll, 1), s=round(s, 3), k=kind, p={k: v for k, v in kw.items()}))
    if clear: excl.append((x, z, clear))
    if block: solid.append((x, z, block))


def face_to(x, z, tx, tz):
    return math.degrees(math.atan2(tx - x, tz - z))


# zones: name, title, [ (x, z, count, reward, title) ]
ZONES = [
    ('Garden', 'Sunken Garden', [(GC[0], GC[1], 200, 'key')]),
    ('Meadow', 'Barnside Meadow', [(*P(56, 122), 800, 'speed'), (*P(55, 91), 1000, 'harvest'), (*P(84, 122), 1400, 'key'), (*P(84, 97), 2000, 'income'), (*P(112, 108), 2000, 'power')]),
    ('Maze', 'The Hay Maze', [(*P(58, 10), 3000, 'speed'), (*P(112, 12), 3500, 'propeller'), (*P(112, 64), 4000, 'income'), (MZ[0], MZ[1], 4000, 'key')]),
    ('Terraces', 'Terrace Steps', [(*P(51, -108), 1500, 'power'), (*P(64, -146), 2400, 'speed'), (*P(77, -103), 1830, 'key'), (*P(90, -145), 3000, 'income'), (*P(104, -106), 3600, 'harvest')]),
    ('Bluffs', 'Sea Bluffs', [(*P(54, -24), 3000, 'speed'), (*P(52, -68), 2930, 'power'), (*P(84, -20), 4000, 'harvest'), (*P(84, -78), 3859, 'propeller'), (*P(106, -54), 4600, 'income')]),
    ('Cave', 'Root Hollow', [(CAVE[0] - 20, CAVE[1] + 4, 4500, 'harvest'), (CAVE[0] + 20, CAVE[1] + 4, 5500, 'income')]),
    ('Gate', 'The Great Gate', [(GI[0] - 30, 24, 7000, 'income'), (GI[0] - 30, -26, 7500, 'propeller'), (GI[0] + 12, 0, 8500, 'power')]),
    ('Secret', 'Secret Patch', [(SC[0], SC[1], 777, 'bigincome')]),
]
TITLES = ['Garden', 'Meadow', 'Maze', 'Terraces', 'Bluffs', 'Cave', 'Gate', 'Secret']

# hub ------------------------------------------------------------------------------
BX, BZ, BY = 14, 9, 3.0
place('Barn', BX, BZ, -90, y=BY, kind='barn', clear=13)


def barn(lx, ly, lz, lyaw, model, kind='', **kw):
    """Barn-local placement (door is +Z)."""
    a = -90 * D2R
    place(model, BX + lx * math.cos(a) + lz * math.sin(a), BZ - lx * math.sin(a) + lz * math.cos(a), lyaw - 90, y=BY + .1 + ly, kind=kind, **kw)


# every key opens one gate: Garden > Meadow > Maze > Terraces > Bluffs
OPENS = {-1: 1, 0: 0, 1: 2, 2: 3, 3: 4}      # zone the key is found in (-1 is the barn) -> zone it opens


def target(x, z, tx, tz, dy):
    """A bullseye on a post, or hanging from a balloon when it is high up or over the sea."""
    g = hat(x, z)
    if dy < 3.2 and g > .8: place('TargetPost', x, z, face_to(x, z, tx, tz), dy=-.05, kind='target', clear=.6)
    else: place('TargetBalloon', x, z, face_to(x, z, tx, tz), y=(max(g, .4) if g > -15 else g) + max(3.2, min(dy, 7.5)), kind='target')


for i, (t, pr, pitch, roll_) in enumerate((('Pitchfork', 90, 0, 90), ('Rake', 240, 0, 90), ('Vacuum', 600, 0, 0), ('Launcher', 1600, 0, 0), ('Beacon', 600, 0, 90))):
    z = 7.6 - i * 3.1
    barn(-6.68, 2.95, z, 90, 'Sign_' + t)
    barn(-6.45, 1.95, z, 90, t, 'shop', tool=t, price=pr, roll=roll_, yawadd=0)
    barn(-6.6, 1.2, z, 90, f'Price_{pr}', 'price', tool=t)
    barn(-6.72, 3.5, z, 90, 'WallLamp', 'lamp')
barn(6.68, 2.9, 3, -90, 'Sign_Collection')
for i in range(10):
    barn(6.35, 1.35 + (i // 5) * .75, 1.4 + (i % 5) * .8, -90, 'Bench' if False else 'FigSlot', 'figslot', id=i)
for k in range(2):
    barn(6.45, 1.28 + k * .75, 3.0, -90, 'Shelf', 'shelf')
barn(6.66, 2.9, -5.5, -90, 'Sign_Replant'); barn(6.66, 1.6, -5.5, -90, 'Lever', 'rescue'); barn(6.72, 3.5, -5.5, -90, 'WallLamp', 'lamp'); barn(6.72, 3.5, 3, -90, 'WallLamp', 'lamp')
barn(0, 0, -5.5, 0, 'Pedestal', 'keyped', field=-1, gate=OPENS[-1])
for lx, ly, lz, yw in ((5.6, 0, 7.8, 5), (5.5, 0, 9.0 - .4, 95), (5.6, .75, 8.0, 20), (4.9, 0, -8.6, 0), (3.6, 0, -8.8, 8), (4.3, .75, -8.7, -6), (-5.6, 0, -8.7, 15)):
    barn(lx, ly, lz, yw, 'HayBale', 'solid')
barn(-5.4, 0, 9.0 - .3, 0, 'Barrel', 'solid'); barn(-4.3, 0, 8.9, 30, 'Barrel', 'solid'); barn(5.8, 0, -2.2, 0, 'Chest', 'chest', coins=40)
barn(0, 5.4, -9.25, 0, 'TargetWall', 'target')
PC = (-11, -15)
place('PortalBase', *PC, kind='portal', clear=10, block=0, dy=.02)
for i in range(6):
    a = i * 60 + 30
    x, z = PC[0] + 8.4 * math.cos(a * D2R), PC[1] + 8.4 * math.sin(a * D2R)
    place(f'Stone{i % 3}', x, z, face_to(x, z, *PC), kind='stone', id=i, block=1, dy=-.05)
for x, z, m_, yw in ((-2.5, 15.5, 'Cart', 50), (2.2, 18, 'Barrel', 0), (1.2, 19, 'Barrel', 30), (-18, 10, 'Bench', 130), (12, -14, 'Bench', -20), (18, -20, 'Scarecrow', 200), (-22, 14, 'Log', 40), (4, -3.2, 'Barrel', 0)):
    place(m_, x, z, yw, kind='solid', clear=1.5, block=.9)
place('Fountain', -20, -2.2 - 6, 60, kind='fountain', buff='speed', clear=2, block=.8)
for a in (195, 120, 75, 10, -20, -70, -100, -150):
    x, z = P(27, a); place('Lantern', x, z, face_to(x, z, 0, 0), kind='lantern', clear=1, block=.3)
place('Chest', *P(31, 75), 200, kind='chest', coins=30); place('Chest', *P(31.5, -92), 10, kind='chest', coins=30); place('CoinPile', *P(31, 140), kind='coins', coins=12); target(*P(31, 2), 0, 0, 7.5)

place('Silo', 29.2, 3.2, -80, kind='solid', clear=3.2, block=2.2); place('HayRoll', 26.5, -4.5, 25, kind='solid', clear=1.4, block=.9); place('HayRoll', 28.3, -6.2, 110, kind='solid', clear=1.4, block=.9)
place('Stump', -24.5, -20.5, 0, kind='solid', clear=1.2, block=.6); place('Crate', 1.6, -5.2, 24, kind='solid', clear=1, block=.5)


def run(pts, model='Fence', L=3.0, clear=.5):
    """Fence or hedge along a line, skipping anything already standing there."""
    qs = []
    for a, b in zip(pts, pts[1:]):
        n = max(1, round(math.dist(a, b) / L)); qs += [(a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
    qs.append(pts[-1]); last = None
    for a, b in zip(qs, qs[1:] + [None]):
        u = None if b is None else [a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), b]
        if u is None or any(math.dist(v, (ex_, ez_)) < er * .8 + .35 for ex_, ez_, er in excl if (ex_, ez_) not in mine for v in u):
            if last and model == 'Fence': place('FencePost', *last[1], last[0], dy=-.06, kind='solid')
            last = None; continue
        yaw = face_to(*a, *b) - 90; y0, y1 = hat(*a), hat(*b)
        place(model, *u[1], yaw, y=(y0 + y1) / 2 - .06, roll=math.degrees(math.atan2(y1 - y0, math.dist(a, b))), s=1, kind='solid')
        for v in u: excl.append((*v, clear)); mine.add(v); solid.append((*v, .25))
        last = (yaw, b)

mine = set()
# gates and posts ---------------------------------------------------------------------
for n, a in GATES.items():
    x, z = P(HR, a)
    place('Gate', x, z, face_to(x, z, 0, 0) + (180 if n == 'Garden' else 0), kind='gate', zone=TITLES.index(n), clear=5)      # the padlock faces whoever arrives with the key
    if n != 'Garden':
        px, pz = P(HR - 3.2, a + 7.5); place('Post_' + n, px, pz, face_to(px, pz, 0, 0) , kind='solid', block=.3)
# garden
place('SellChute', GC[0] + 12, 5.5, -120, kind='sell', cost=0, zone=0, clear=2.4, block=1)
place('Pedestal', GC[0] + 14, -5.5, 120, kind='keyped', field=0, gate=OPENS[0], clear=2, block=.6)
place('Chest', GC[0] - 17, 9, 120, kind='chest', coins=3); place('CoinPile', GC[0] - 6, -19, kind='coins', coins=1.5); place('CoinPile', GC[0] - 4, 19, kind='coins', coins=1.5)
place('Scarecrow', GC[0] - 1.5, 0, 90, kind='solid', clear=3.2, block=.4); target(GC[0] - 17, -8, GC[0], 0, 3.6)

# maze walls
N, CS = 6, 8
walls = {(i, j, d) for i in range(N + 1) for j in range(N + 1) for d in (0, 1) if (d == 0 and i < N) or (d == 1 and j < N)}
seen, st = {(0, 0)}, [(0, 0)]
mr = random.Random(5)
while st:
    i, j = st[-1]
    nb = [(di, dj) for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= i + di < N and 0 <= j + dj < N and (i + di, j + dj) not in seen]
    if not nb:
        st.pop(); continue
    di, dj = mr.choice(nb)
    walls.discard({(1, 0): (i + 1, j, 1), (-1, 0): (i, j, 1), (0, 1): (i, j + 1, 0), (0, -1): (i, j, 0)}[(di, dj)])
    seen.add((i + di, j + dj)); st.append((i + di, j + dj))
for w_ in ((3, 2, 1), (3, 3, 1), (2, 3, 0), (3, 3, 0), (0, 0, 1), (5, 6, 0), (6, 1, 1)):
    walls.discard(w_)
hay = []
for i, j, d in sorted(walls):
    x, z = MZ[0] - MS + i * CS, MZ[1] - MS + j * CS
    for k in (2, 6):
        wx, wz = (x + k, z) if d == 0 else (x, z + k)
        place('HayWall', wx, wz, 0 if d == 0 else 90, kind='solid', dy=-.1); hay.append((wx, wz, d))

# fences beside the lanes into each area, and round the edge of the hub
for n, a in GATES.items():
    if n == 'Garden': continue
    ux, uz = P(1, a)
    for sd in (-1, 1):
        base = lambda r: (ux * r - uz * 2.75 * sd, uz * r + ux * 2.75 * sd)
        run([base(40.5), base(52.5 if n != 'Terraces' else 46.5)])
FR = 32.4
gs = sorted((a + 360) % 360 for a in GATES.values())
for gi_, (a, b) in enumerate(zip(gs, gs[1:] + [gs[0] + 360])):
    a0, a1 = a + 10.5, b - 10.5; n = max(1, round((a1 - a0) * D2R * FR / 3))
    run([P(FR, a0 + (a1 - a0) * i / n) for i in range(n + 1)], 'Hedge' if gi_ % 2 else 'Fence')

# terraces: retaining walls + elevator to the cave
for q in (57, 70, 83, 96):
    a = 202.5
    while a < 270:
        x, z = P(q + .2, a)
        rr = q + .2 - float(fbm(np.array(x), np.array(z), 20, 5)) * 1.8
        x, z = P(rr, a)
        if abs(a - (TA + 360)) * D2R * q > 4.3 and coast(np.array(x), np.array(z)) < -6:
            place('StoneWall', x, z, face_to(x, z, 0, 0), y=hat(*P(rr - 1.2, a)) - .1, s=1.12, kind='deco'); place('StoneWall', x * 1.004, z * 1.004, face_to(x, z, 0, 0), y=hat(*P(rr - 1.2, a)) + .95, s=1.12, kind='deco')
        a += 2.85 / q / D2R
place('Elevator', LX, LZ, 0, kind='elevator', to='cave', clear=4.5, block=2.1)
place('LiftRails', CAVE[0], CAVE[1] - 30, 0, kind='elevator', to='terraces', clear=5, block=1.8)

# sell points, robots, fountains, treasure per zone ----------------------------------------
def sell(x, z, zone, cost):
    place('SellChute', x, z, rng.uniform(0, 360), kind='sell', cost=cost, zone=zone, clear=2.6, block=1)
def bot(x, z, t, cost):
    place('Robot' + t, x, z, rng.uniform(0, 360), kind='robot', type=t, cost=cost, clear=1.7)
def near(r, a, *q): return P(r, a)

sell(*P(44, 112), 1, 0); sell(*P(70, 108), 1, 60); sell(*P(98, 116), 1, 120)
bot(*P(46, 120), 'Collector', 150); bot(*P(69, 101), 'Plucker', 220); bot(*P(71, 124), 'Hauler', 320)
sell(*P(45, 30), 2, 0); sell(MZ[0], MZ[1] - 1.5, 2, 300); sell(*P(112, 36), 2, 250); sell(*P(86, 7), 2, 250)
bot(MZ[0] + 3, MZ[1] + 3, 'Plucker', 500); bot(MZ[0] - 3, MZ[1] + 3, 'Collector', 500); bot(*P(98, 6), 'Hauler', 600)
sell(*P(46, -120), 3, 0); sell(*P(63, -118), 3, 300); sell(*P(77, -134), 3, 300); sell(*P(90, -118), 3, 300)
bot(*P(63, -134), 'Plucker', 700); bot(*P(90, -132), 'Collector', 700)
sell(*P(45, -50), 4, 0); sell(*P(66, -30), 4, 400); sell(m0[0] + 2, m0[1], 4, 400); sell(m1[0], m1[1], 4, 400); sell(*P(90, -84), 4, 400)
bot(*P(56, -44), 'Plucker', 900); bot(*P(94, -22), 'Collector', 900); bot(*P(72, -82), 'Hauler', 900)
sell(CAVE[0], CAVE[1] + 4, 5, 0); sell(CAVE[0] - 2, CAVE[1] + 30, 5, 450); bot(CAVE[0] + 5, CAVE[1] - 16, 'Plucker', 900); bot(CAVE[0] - 5, CAVE[1] - 16, 'Collector', 900)
sell(GI[0] - 44, 5, 6, 0); sell(GI[0] - 14, 24, 6, 500); sell(GI[0] - 14, -24, 6, 500); sell(GI[0] + 24, 14, 6, 500)
bot(GI[0] - 46, -6, 'Plucker', 1200); bot(GI[0] - 40, -8, 'Collector', 1200); bot(GI[0] - 40, 10, 'Hauler', 1200)
sell(SC[0] + 4, SC[1] - 4, 7, 0)
for (x, z), b in ((P(76, 109), 'income'), (P(50, 60), 'speed'), (P(108, -130), 'harvest'), (P(62, -78), 'income'), ((CAVE[0] - 4, CAVE[1] - 24), 'harvest'), ((GI[0] - 20, 2), 'income')):
    place('Fountain', x, z, rng.uniform(0, 360), kind='fountain', buff=b, clear=2.4, block=.8)
# key / propeller pedestals beside their fields
fi = 0
for zi, (zn, tt, fl) in enumerate(ZONES):
    for x, z, n, rw in fl:
        if rw in ('key', 'propeller') and zi > 0:
            off = {(2, 'key'): (MZ[0] - 2, MZ[1] - 5)}.get((zi, rw), (x + 3.5, z + 2))
            place('Pedestal', *off, rng.uniform(0, 360), kind='keyped', field=fi, reward=rw, gate=OPENS.get(zi, 0), clear=2.2, block=.6)
        fi += 1
for (x, z), c in ((P(60, 138), 60), (P(118, 92), 90), (P(122, 120), 80), (P(122, 22), 200), (P(60, 66), 150), ((MZ[0] + 20, MZ[1] + 20), 260), (P(112, -140), 250), (P(84, -95), 220), (P(58, -8), 300), ((m2[0], m2[1] + 2), 500), ((CAVE[0] + 33, CAVE[1] + 12), 400), ((CAVE[0] - 33, CAVE[1] + 10), 400), ((GI[0] - 20, 46), 700), ((GI[0] + 5, -44), 700)):
    place('Chest', x, z, rng.uniform(0, 360), kind='chest', coins=c, clear=1.3)
for (x, z), c in ((P(66, 80), 25), (P(106, 130), 30), (P(50, 48), 60), (P(124, 50), 80), (P(74, -152), 70), (P(110, -118), 90), (P(118, -30), 120), (P(60, -84), 120), ((CAVE[0], CAVE[1] + 36), 150), ((GI[0] + 30, 34), 250)):
    place('CoinPile', x, z, kind='coins', coins=c, clear=.8)
figs = ['Farmer', 'Chef', 'Cactus', 'Pirate', 'Viking', 'Ninja', 'Wizard', 'Astronaut', 'King', 'Golden']
figat = [P(32, 60), P(120, 100), (MZ[0] - 20, MZ[1] + 20.5), P(118, 6), P(115, -152), P(56, -92), (m2[0] + 6, m2[1] - 5), (CAVE[0] + 25, CAVE[1] - 24), (GI[0] - 52, -14), (SC[0] - 5, SC[1] + 4)]
for i, ((x, z), f) in enumerate(zip(figat, figs)):
    place('Fig_' + f, x, z, rng.uniform(0, 360), kind='figurine', id=i, clear=.8, s=1.2)
for (x, z), dy in ((P(128, 110), 1.5), (P(60, 145), 10), (P(90, 76), 11), (P(126, 34), 2), (MZ, 7), (P(60, -158), 10), (P(112, -97), 10), (P(80, -85), 10), (P(146, -52), 0), ((m2[0] - 9, m2[1] + 3), 2), ((CAVE[0] + 36, CAVE[1]), 5), ((CAVE[0] - 30, CAVE[1] - 22), 5), ((GI[0], 60), 1), ((GI[0] + 40, -24), 5), (P(150, 60), 0), ((170, 8), 0)):
    target(x, z, *((0, 0) if x < 150 and z > -200 else (GI if z > -200 else CAVE)), dy)

# bluffs extras: windmill, giant beet on an islet with stepping slabs, radio on the far mesa
place('Windmill', m0[0] - 4, m0[1] - 5, 150, kind='windmill', clear=4, block=2.6)
IS = P(142, -74)
w = 1 - sm(6, 10, np.hypot(X - IS[0], Z - IS[1])); h = np.maximum(h, (h * (1 - w) + 3.2 * w)).astype(np.float32)
place('GiantBeet', *IS, 0, kind='giant', dy=1.1, block=1.4); place('Rock1', IS[0] + 1.6, IS[1] + .6, 40, s=1.1, kind='solid'); place('Rock2', IS[0] - 1.4, IS[1] + 1, 10, s=1.3, kind='solid')
for i in range(4):
    t = (i + .6) / 4.3; e0, e1 = P(119, -72), P(137, -74)
    place('Slab', e0[0] + (e1[0] - e0[0]) * t, e0[1] + (e1[1] - e0[1]) * t + (i % 2) * 1.2, i * 70, y=1.6 + i * .25, kind='solid', s=.95)
place('Radio', m2[0] - 3, m2[1] - 4, 30, dy=.5, kind='pickup', tool='Airstrike', clear=1.5, s=1.8)

# great gate
place('Stairs', 267.5, 0, -90, kind='solid', y=3.5, clear=6); place('GreatGate', 287, 0, -90, kind='greatgate', clear=8, y=6.3)
place('JuiceTable', 299, 0, 0, kind='solid'); place('Juice', 299, 0, 0, dy=.92, kind='juice', s=1.4)
for i, (x, z) in enumerate(((GI[0] - 8, 38), (GI[0] - 8, -38), (GI[0] + 24, -16))):
    place('SoulPylon', x, z, face_to(x, z, *GI), kind='pylon', id=i, clear=3, block=1.1)
place('PortalBase', GI[0] - 50, 0, 0, kind='portalback', clear=7, dy=.02)
for i in range(14):
    a = i / 14 * 6.283; r_ = 14 + (i % 3) * 9
    place('Lantern', CAVE[0] + math.cos(a) * r_, CAVE[1] + 2 + math.sin(a) * r_, rng.uniform(0, 360), kind='lantern', bright=1, clear=.9, block=.3)

# ---- masks ---------------------------------------------------------------------------------
gz, gx = np.gradient(h)
slope = np.hypot(gx, gz)
steep = np.maximum.reduce([np.roll(np.roll(slope, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1)]) > .95
blocked = (BD < 2.4) | (slope > 1.15) | ((h < .35) & ~cv) | (cv & (CR > 40))
blocked |= ~cv & (Z < -160)
# gate gaps stay open
for n, a in GATES.items():
    blocked &= ~(np.hypot(X - P(HR, a)[0], Z - P(HR, a)[1]) < 1.8)
for wx, wz, d in hay:
    blocked |= (abs(X - wx) <= (2.2 if d == 0 else .9)) & (abs(Z - wz) <= (.9 if d == 0 else 2.2))
for x, z, r in solid:
    blocked |= np.hypot(X - x, Z - z) < r + .25
bx0, bx1, bz0, bz1 = BX - 10, BX + 10, BZ - 7, BZ + 7
_in = (X > bx0 - .6) & (X < bx1 + .6) & (Z > bz0 - .6) & (Z < bz1 + .6)
blocked |= _in & ~((X > bx0 + 1) & (X < bx1 - 1) & (Z > bz0 + 1.5) & (Z < bz1 - 1.5)) & ~(np.abs(Z - BZ) < 1.6)      # walls, with a door at each end
blocked |= (X > bx0 - 2.6) & (X < bx1 + 2.6) & ~((X > bx0 + 1) & (X < bx1 - 1)) & (np.abs(np.abs(Z - BZ) - 2.5) < .8)      # open door leaves


def mask_at(M, x, z):
    return M[np.clip(np.round(z - Z0).astype(int), 0, H - 1), np.clip(np.round(x - X0).astype(int), 0, W - 1)]


def in_zone(zi, x, z):
    r, a = np.hypot(x, z), (np.degrees(np.arctan2(z, x)) + 360) % 360
    c = coast(x, z)
    def sector(a0, a1): return (((a - a0) % 360) < ((a1 - a0) % 360)) & (r > HR + 4) & (c < -8)
    secret = np.hypot(x - SC[0], z - SC[1])
    return {0: np.hypot(x - GC[0], z - GC[1]) < 19.5, 1: sector(73, 150) & (secret > 13), 2: sector(-3, 73), 3: sector(200, 272), 4: sector(272, 357),
            5: np.hypot(x - CAVE[0], z - CAVE[1]) < 37, 6: (np.hypot(x - GI[0], z - GI[1]) < 58) & (c < -9) & (x < 266), 7: secret < 9}[zi]


# ---- beets -----------------------------------------------------------------------------------
SPS = dict(Garden=.43, Secret=.37)
fields, beets_out, fidx = [], [], 0
soil = np.zeros((H * 2, W * 2), np.float32)
pathm = np.zeros((H * 2, W * 2), np.float32)
for zi, (zn, tt, fl) in enumerate(ZONES):
    S = np.array([(f[0], f[1]) for f in fl], np.float32)
    cx, cz = S.mean(0)
    R_ = 80
    SP = SPS.get(zn, .52)
    gx_, gz_ = np.meshgrid(np.arange(cx - R_, cx + R_, SP), np.arange(cz - R_, cz + R_, SP * .92))
    gx_ = gx_ + (np.arange(gx_.shape[0])[:, None] % 2) * SP / 2
    x = (gx_ + nrg.uniform(-.1, .1, gx_.shape)).ravel().astype(np.float32)
    z = (gz_ + nrg.uniform(-.1, .1, gx_.shape)).ravel().astype(np.float32)
    ok = in_zone(zi, x, z)
    for ex_, ez_, er in excl:
        ok &= np.hypot(x - ex_, z - ez_) > er
    x, z = x[ok], z[ok]
    ok = ~mask_at(blocked, x, z) & ~mask_at(steep, x, z) & (mask_at(BD, x, z) > (2.6 if zi == 7 else 3.6))
    # trunk path from the gate into the zone
    if zn in GATES and zi:
        a = GATES[zn]
        tr = min(seg(x, z, P(HR, a), P(108 if zn in ('Terraces', 'Meadow') else 60, a)), key=lambda q: 0)[0]
        ok &= seg(x, z, P(HR, a), P(106 if zn in ('Terraces',) else 58, a))[0] > 2.0
    if zi == 0: ok &= (np.hypot(x - GC[0], z - GC[1]) > 9.3) & (np.hypot(x - GC[0], z - GC[1]) < 10.5)
    x, z = x[ok], z[ok]
    nx, nz = x + fbm(x, z, 9, 21, 2) * 2.2, z + fbm(x, z, 9, 22, 2) * 2.2
    d = np.hypot(nx[:, None] - S[None, :, 0], nz[:, None] - S[None, :, 1])
    if zn == 'Maze':   # the maze interior is its own field
        inside = np.maximum(abs(x - MZ[0]), abs(z - MZ[1])) < MS - .8
        outside = np.maximum(abs(x - MZ[0]), abs(z - MZ[1])) > MS + 2.4
        d[:, 3] = np.where(inside, 0.01 + d[:, 3] * .001, 999)
        d[:, :3] = np.where(outside[:, None], d[:, :3], 999)
    own = d.argmin(1)
    dm = np.sort(d, 1)
    sep = (dm[:, 1] - dm[:, 0]) if len(fl) > 1 else np.full(len(x), 99)
    for k, f in enumerate(fl):
        sel = np.where((own == k) & (sep > dict(Maze=.9, Terraces=1.3, Bluffs=1.4).get(zn, 1.8)) & (d[:, k] < 900))[0]
        jitter = fbm(x[sel], z[sel], 6, 30 + k, 2) * 1.5
        if zi == 0:
            sel = sel[np.argsort(np.abs(np.degrees(np.arctan2(z[sel], x[sel] - GC[0])) + 40))]
            pick = sel[np.linspace(0, len(sel) - 1, min(len(sel), f[2])).astype(int)] if False else sel[:f[2]]
        else:
            pick = sel[np.argsort(d[sel, k] + jitter)][:f[2]]
        n = len(pick)
        if n < f[2]: print(f'WORLD WARN {zn}{k + 1}: only room for {n}/{f[2]}')
        fx, fz = x[pick], z[pick]
        order = np.lexsort((np.floor(fx / 4), np.floor(fz / 4)))
        fx, fz = fx[order], fz[order]
        beets_out.append((np.full(n, fidx, np.uint8), fx, fz))
        u, v = np.clip(((fx - X0) * 2).astype(int), 1, W * 2 - 2), np.clip(((fz - Z0) * 2).astype(int), 1, H * 2 - 2)
        for du in (-1, 0, 1):
            for dv in (-1, 0, 1): soil[v + dv, u + du] = 1
        fields.append(dict(id=fidx, zone=zi, num=k + 1, count=int(n), reward=f[3], x=float(fx.mean()), z=float(fz.mean())))
        fidx += 1
total = sum(len(b[1]) for b in beets_out)
print('WORLD beets', total, 'fields', len(fields))

# ---- splat (2 px/m): R soil, G path, B sand, A grass density -----------------------------------------
xx, zz = np.meshgrid(np.arange(W * 2) / 2 + X0, np.arange(H * 2) / 2 + Z0)
def blur(a, n=2):
    for _ in range(n):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    return a
wob = fbm(xx, zz, 5, 40, 3) * .9
pd = np.full(xx.shape, 99., np.float32)
paths = [((-62, 0), (-20, 0)), ((-20, 0), (4, 9)), ((-20, 0), (PC[0], PC[1]))]
for n, a in GATES.items():
    if n != 'Garden': paths += [(P(8, a), P(HR + 4, a)), (P(HR, a), P(56 if n != 'Terraces' else 108, a))]
paths += [((-8, 4), P(8, a)) for a in (GATES['Meadow'], GATES['Maze'], GATES['Bluffs'], GATES['Terraces'])] + [((GI[0] - 48, 0), (268, 0)), ((GC[0] + 12, 2), (-62, 0))]
for a, b in paths: pd = np.minimum(pd, seg(xx, zz, a, b)[0])
pathm = 1 - sm(1.1, 2.6, pd + wob)
barn_in = (xx > bx0) & (xx < bx1) & (zz > bz0) & (zz < bz1)
cst = coast(xx, zz)
sand = sm(-9, -5, cst + wob * 2) * (zz > -170)
soilb = np.clip(blur(soil, 3) * 1.3, 0, 1)
hh = np.repeat(np.repeat(h, 2, 0), 2, 1)
sl = np.repeat(np.repeat(slope, 2, 0), 2, 1)
grass = np.clip(1 - soilb * 1.6 - pathm * 1.3 - sand * 1.4, 0, 1) * (sl < .9) * ~((xx > bx0 - .9) & (xx < bx1 + .9) & (zz > bz0 - .9) & (zz < bz1 + .9)) * (hh > .8)
for x, z, r in excl:
    if r > 4: grass *= sm(r * .55, r * .7, np.hypot(xx - x, zz - z)) if (x, z) in (PC, (GI[0] - 50, 0)) else 1
grass = grass * ~((abs(xx - LX) < 3.1) & (abs(zz - LZ) < 3.1)) * ~((xx > 258) & (xx < 284) & (abs(zz) < 5.2))
cavepx = (np.hypot(xx - CAVE[0], zz - CAVE[1]) < 60)
grass = np.where(cavepx, np.clip(1 - soilb * 1.6, 0, 1) * .25 * (sl < .9), grass)
pathm = np.where(cavepx, .85, pathm)


def save_img(name, rgba, path):
    im = bpy.data.images.new(name, rgba.shape[1], rgba.shape[0], alpha=True, float_buffer=False)
    im.colorspace_settings.name = 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.ascontiguousarray(rgba, np.float32).ravel())
    im.filepath_raw, im.file_format = path, 'PNG'
    im.save()


RES = os.path.join(ROOT, 'game', 'Assets', 'Resources', 'World')
os.makedirs(RES, exist_ok=True)
soilb = np.where((xx > bx0 - .3) & (xx < bx1 + .3) & (zz > bz0 - .3) & (zz < bz1 + .3), 1, soilb)      # bare earth under the barn floor
save_img('splat', np.stack([soilb, pathm, sand, grass], -1), os.path.join(RES, 'splat.png'))

# ---- parchment map --------------------------------------------------------------------------------
mz0 = (-152 - Z0) * 2
sub = slice(mz0, H * 2)
land = sm(2, -2, cst) [sub] if False else 1 - sm(-2, 1, cst)[sub]
paper, ink = np.array([.96, .90, .76]), np.array([.80, .69, .47])
img = paper[None, None] * (1 - land[..., None]) + ink[None, None] * land[..., None]
gy2, gx2 = np.gradient(hh[sub]); sh = np.clip((gx2 - gy2) * .10, -.16, .16); img = img + sh[..., None] * land[..., None]
img = img * (1 - .30 * soilb[sub][..., None] * np.array([1.0, .75, 1.1])) ; img = img * (1 - .0) + pathm[sub][..., None] * land[..., None] * .10
bd2 = np.repeat(np.repeat(BD, 2, 0), 2, 1)[sub]; img = img * (1 - .34 * ((1 - sm(1.2, 3.2, bd2)) * land)[..., None])
edge = np.exp(-(cst[sub] / 1.6) ** 2); img = img * (1 - .35 * edge[..., None])
ba = barn_in[sub]; img[ba] = (.72, .25, .2)
for wx, wz, d in hay:
    m_ = (abs(xx[sub] - wx) <= (2.1 if d == 0 else .6)) & (abs(zz[sub] - wz) <= (.6 if d == 0 else 2.1)); img[m_] = (.82, .62, .2)
save_img('map', np.concatenate([np.clip(img, 0, 1), np.ones(img.shape[:2] + (1,))], -1), os.path.join(RES, 'map.png'))

# ---- nature scatter --------------------------------------------------------------------------------
def free(x, z, r):
    ii = [(int((x + dx - X0) * 2), int((z + dz - Z0) * 2)) for dx, dz in ((0, 0), (r, 0), (-r, 0), (0, r), (0, -r))]
    return all(0 < i < W * 2 and 0 < j < H * 2 and soilb[j, i] < .05 and pathm[j, i] < .3 and sand[j, i] < .6 for i, j in ii)


placed = []
def scatter(models, n, r, scale, kind='deco', tall=0, cond=None, gap=3.0, block=0):
    k = t = 0
    while k < n and t < n * 60:
        t += 1
        x, z = rng.uniform(X0 + 5, X1 - 5), rng.uniform(-150, Z1 - 5)
        if hat(x, z) < 1.4 or not free(x, z, r) or any((x - a) ** 2 + (z - b) ** 2 < (c + r) ** 2 for a, b, c in excl): continue
        if cond and not cond(x, z): continue
        if any((x - a) ** 2 + (z - b) ** 2 < (gap + g) ** 2 for a, b, g in placed): continue
        if bx0 - 3 < x < bx1 + 3 and bz0 - 3 < z < bz1 + 3: continue
        if 262 < x and abs(z) < 12: continue
        placed.append((x, z, gap)); k += 1
        place(rng.choice(models), x, z, rng.uniform(0, 360), s=rng.uniform(*scale), kind=kind, dy=-.05)
        if block: blocked[int(round(z - Z0)), int(round(x - X0))] = True
    print('WORLD scatter', models[0], k)


bdat = lambda x, z: float(BD[int(round(z - Z0)), int(round(x - X0))])
scatter(['TreeA', 'TreeB', 'TreeA', 'TreeC'], 190, 1.6, (.85, 1.35), 'tree', cond=lambda x, z: bdat(x, z) > 3.2, gap=2.0, block=1)
scatter(['TreePink'], 26, 1.6, (.9, 1.3), 'tree', cond=lambda x, z: bdat(x, z) > 3.2, gap=2.2, block=1)
scatter(['BushA', 'BushB'], 360, .8, (.8, 1.5), 'deco', gap=.7)
scatter(['Rock0', 'Rock1', 'Rock2'], 60, 1.2, (.6, 1.3), 'solid', gap=1.0, cond=lambda x, z: bdat(x, z) > 3, block=1)
scatter(['Mushroom'], 45, .5, (.8, 1.8), 'deco', gap=.4)
scatter(['Log', 'Stump'], 18, 1.6, (.8, 1.2), 'solid', gap=1.5, block=1)
scatter(['HayRoll'], 16, 1.3, (.85, 1.1), 'solid', gap=1.6, block=1, cond=lambda x, z: bdat(x, z) > 3 and (math.degrees(math.atan2(z, x)) % 360 < 150 or x > 200))


def cave_scatter(models, n, r0, r1, scale, kind='deco', gap=1.0, block=0, roof=False):
    k = t = 0
    while k < n and t < n * 80:
        t += 1
        a, q = rng.uniform(0, 6.283), math.sqrt(rng.uniform(r0 * r0, r1 * r1)); x, z = CAVE[0] + math.cos(a) * q, CAVE[1] + math.sin(a) * q
        if not roof:
            i, j = int((x - X0) * 2), int((z - Z0) * 2)
            if soilb[max(0, j - 2):j + 3, max(0, i - 2):i + 3].max() > .05 or any((x - a_) ** 2 + (z - b_) ** 2 < (c_ + gap * .6) ** 2 for a_, b_, c_ in excl): continue
            if abs(x - CAVE[0]) < 4.5 and z < CAVE[1] - 6: continue
            if any((x - a_) ** 2 + (z - b_) ** 2 < (gap + g_) ** 2 for a_, b_, g_ in placed): continue
            placed.append((x, z, gap))
        k += 1
        if roof: place(rng.choice(models), x, z, rng.uniform(0, 360), y=-42 + 22 * math.sqrt(max(.05, 1 - (q / 52) ** 2)) + .6, s=rng.uniform(*scale), pitch=180, kind=kind)
        else: place(rng.choice(models), x, z, rng.uniform(0, 360), s=rng.uniform(*scale), kind=kind, dy=-.1)
        if block: blocked[int(round(z - Z0)), int(round(x - X0))] = True
    print('WORLD cave', models[0], k)


cave_scatter(['Stalagmite0', 'Stalagmite1'], 26, 30, 42, (.7, 1.5), 'solid', 1.7, 1)
cave_scatter(['Crystal0', 'Crystal1'], 30, 8, 41, (.6, 1.5), 'solid', 1.2, 1)
cave_scatter(['GlowShroom'], 34, 6, 41, (.6, 1.5), 'deco', .7)
cave_scatter(['Stalagmite0', 'Stalagmite1'], 60, 4, 44, (.7, 1.9), 'deco', roof=True)
for i in range(6):
    a = i / 6 * 6.283 + .25; place('RootArch', CAVE[0] + math.cos(a) * 41, CAVE[1] + math.sin(a) * 41, face_to(CAVE[0] + math.cos(a) * 41, CAVE[1] + math.sin(a) * 41, *CAVE), dy=-.4, s=1.5, kind='deco')
for i in range(15):
    z = CAVE[1] - 24 + i * 3.55; place('Rail', CAVE[0] + 2.8, z, 0, kind='rail', dy=-.02)
place('Minecart', CAVE[0] + 2.8, CAVE[1] + 24, 0, kind='solid', dy=.12); place('Minecart', CAVE[0] + 2.8, CAVE[1] - 14, 0, kind='solid', dy=.12)
# cliffs along barriers
ci = 0
done = []
for a, b in bar:
    L = math.dist(a, b)
    n = max(1, round(L / 5.6))
    for i in range(n):
        t = (i + .5) / n
        x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        if coast(np.array(x), np.array(z)) > 9 or any(math.dist((x, z), q) < 3.6 for q in done): continue
        done.append((x, z))
        yaw = face_to(a[0], a[1], b[0], b[1]) + 90 + (180 if ci % 2 else 0) + rng.uniform(-9, 9)
        s = rng.uniform(.62, .9)
        # keep cliffs beside gates slim so the gate reads
        ng = min(math.dist((x, z), P(HR, g)) for g in GATES.values())
        if ng < 7: s = .52
        place(f'Cliff{rng.randrange(4)}', x, z, yaw, s=s, dy=-2.6, kind='cliff'); ci += 1
        if rng.random() < .5:      # greenery where the rock meets the ground
            side = rng.choice((-1, 1)); bx_, bz_ = x - (b[1] - a[1]) / L * side * 3.1 * s + rng.uniform(-1, 1), z + (b[0] - a[0]) / L * side * 3.1 * s + rng.uniform(-1, 1)
            if free(bx_, bz_, .5) and hat(bx_, bz_) > 1.2 and not any((bx_ - u) ** 2 + (bz_ - v) ** 2 < (w_ * .8 + .5) ** 2 for u, v, w_ in excl): place(rng.choice(('BushA', 'BushB', 'BushA')), bx_, bz_, rng.uniform(0, 360), s=rng.uniform(.7, 1.5), kind='deco', dy=-.1)
        if rng.random() < .28:
            side = rng.choice((-1, 1)); nx_, nz_ = -(b[1] - a[1]) / L * side, (b[0] - a[0]) / L * side
            place('Ivy', x + nx_ * 2.5 * s, z + nz_ * 2.5 * s, face_to(0, 0, nx_, nz_), dy=rng.uniform(5.5, 8) * s, s=rng.uniform(.9, 1.4), kind='deco')
print('WORLD cliffs', ci)
for i in range(16):  # sea stacks on the horizon
    a = i / 16 * 360 + rng.uniform(-8, 8); r_ = rng.uniform(210, 300)
    place('Mesa', 90 + r_ * 1.35 * math.cos(a * D2R), r_ * math.sin(a * D2R), rng.uniform(0, 360), y=-6, s=rng.uniform(1.6, 4.2), kind='far')

# trees near an edge: let the roots reach the lowest ground around them
for i in items:
    if i['k'] != 'tree' or i['y'] < -10: continue
    lo = min(hat(i['x'] + math.cos(a * .785) * r * i['s'], i['z'] + math.sin(a * .785) * r * i['s']) for a in range(8) for r in (.95, 1.5))
    if i['y'] - lo > 1.3: i['k'] = 'drop'
    i['y'] = round(min(i['y'], lo + .25), 3)
items[:] = [i for i in items if i['k'] != 'drop']

# ---- write data ---------------------------------------------------------------------------------------
with open(os.path.join(RES, 'world.bytes'), 'wb') as f:
    f.write(struct.pack('<4siiiii', b'BEET', 1, X0, Z0, W, H))
    f.write(h.astype('<f4').tobytes())
    f.write(blocked.astype(np.uint8).tobytes())
    f.write((np.clip(grass[::2, ::2], 0, 1) * 255).astype(np.uint8).tobytes())
    f.write(struct.pack('<i', total))
    f.write(np.concatenate([b[0] for b in beets_out]).tobytes())
    f.write(np.concatenate([b[1] for b in beets_out]).astype('<f4').tobytes())
    f.write(np.concatenate([b[2] for b in beets_out]).astype('<f4').tobytes())
meta = dict(zones=[dict(id=i, key=z[0], title=z[1]) for i, z in enumerate(ZONES)], fields=fields, barriers=[dict(ax=a[0], az=a[1], bx=b[0], bz=b[1]) for a, b in bar],
            spawn=dict(x=GC[0] + 3.5, z=-5, yaw=62), cave=dict(x=CAVE[0], z=CAVE[1], r=44), mapRect=dict(x0=X0, z0=-152, x1=X1 + .5, z1=Z1 + .5))
json.dump(meta, open(os.path.join(RES, 'meta.json'), 'w'))
json.dump(dict(items=[dict(i, p=[dict(k=k, v=str(v)) for k, v in i['p'].items()]) for i in items]), open(os.path.join(ROOT, 'game', 'Assets', 'Editor', 'placements.json'), 'w'))
print('WORLD placements', len(items))

# ---- terrain tiles ----------------------------------------------------------------------------------------
reset()
_T = 60
vn = np.stack([-gx, np.ones_like(h), -gz], -1)
for tj in range(0, H - 1, _T):
    for ti in range(0, W - 1, _T):
        j1, i1 = min(tj + _T, H - 1), min(ti + _T, W - 1)
        sub_h = h[tj:j1 + 1, ti:i1 + 1]
        if sub_h.max() < -3 and not cv[tj:j1 + 1, ti:i1 + 1].any(): continue
        nj, ni = sub_h.shape
        co = np.stack([-X[tj:j1 + 1, ti:i1 + 1], -Z[tj:j1 + 1, ti:i1 + 1], sub_h], -1).reshape(-1, 3)
        idx = np.arange(nj * ni).reshape(nj, ni)
        q = np.stack([idx[:-1, :-1], idx[1:, :-1], idx[1:, 1:], idx[:-1, 1:]], -1).reshape(-1, 4)
        keep = ~((sub_h[:-1, :-1] < -4.5) & ~cv[tj:j1, ti:i1]).ravel()
        if cv[tj:j1, ti:i1].any(): keep &= (~cv[tj:j1, ti:i1] | (CR[tj:j1, ti:i1] < 52)).ravel()
        qx, qz = (X[tj:j1, ti:i1] + .5).ravel(), (Z[tj:j1, ti:i1] + .5).ravel()
        for hx, hz in (PC, (GI[0] - 50, 0)): keep &= np.hypot(qx - hx, qz - hz) > 1.65
        keep &= ~((abs(qx - LX) < 1.2) & (abs(qz - LZ) < 1.2))
        q = q[keep]
        if not len(q): continue
        me = bpy.data.meshes.new(f'Terrain_{ti}_{tj}')
        me.from_pydata(co.tolist(), [], q[:, ::-1].tolist())
        ob = bpy.data.objects.new(me.name, me)
        bpy.context.scene.collection.objects.link(ob)
        me.materials.append(material('Terrain'))
        me.normals_split_custom_set_from_vertices([(-v[0], -v[2], v[1]) for v in (vn[tj:j1 + 1, ti:i1 + 1].reshape(-1, 3) / np.linalg.norm(vn[tj:j1 + 1, ti:i1 + 1].reshape(-1, 3), axis=1)[:, None]).tolist()])
# cave ceiling
b = bmesh.new()
bmesh.ops.create_uvsphere(b, u_segments=40, v_segments=20, radius=1)
for v in b.verts:
    n = noise.noise(v.co * 5) * .07 + noise.noise(v.co * 13) * .04
    k = 1 + n
    v.co = Vector((-CAVE[0] + v.co.x * 52 * k, -CAVE[1] + v.co.y * 52 * k, -42 + max(-.1, v.co.z) * 22 * k))
bmesh.ops.reverse_faces(b, faces=b.faces[:])
me = bpy.data.meshes.new('CaveCeiling'); b.to_mesh(me); ob = bpy.data.objects.new('CaveCeiling', me); bpy.context.scene.collection.objects.link(ob); me.materials.append(material('CaveRock'))
bpy.ops.object.select_all(action='SELECT')
os.makedirs(os.path.join(MODELS, 'World'), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, 'World', 'Terrain.fbx'), use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
print('WORLD terrain tiles', len(bpy.data.objects))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, 'blender', 'world.blend'), compress=True)
