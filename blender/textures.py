"""Procedural detail textures and UI glyphs. Run with: uv run --with pillow --with numpy --with scipy --with resvg-py"""
import os, math, random, io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter, map_coordinates
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'game/Assets/Textures/')
IC = os.path.join(ROOT, 'game/Assets/Resources/Icons/')
N = 512
rg = np.random.default_rng(3)
G = lambda a, s: gaussian_filter(a, s, mode='wrap')


def norm(a, lo=0, hi=1):
    a = (a - a.min()) / (a.max() - a.min() + 1e-9)
    return lo + a * (hi - lo)


def fbm(n=N, scales=(64, 32, 16, 8, 4), p=.6, seed=0):
    r = np.random.default_rng(seed)
    o = 0
    for i, s in enumerate(scales):
        o = o + p ** i * norm(G(r.standard_normal((n, n)), s), -1, 1)
    return norm(o)


def save(a, name):
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(T + name + '.png')


y, x = np.mgrid[0:N, 0:N]
# wood: grain along U, wobbling rings + fine fibres (0.5 = neutral)
w = norm(G(rg.standard_normal((N, N)), (5, 90)), -1, 1)
rings = np.sin((y / N * 2 * math.pi * 7) + w * 6)
fib = norm(G(rg.standard_normal((N, N)), (.8, 40)), -1, 1)
save(.5 + .055 * rings + .13 * fib + .05 * w, 'Wood')
b = norm(G(rg.standard_normal((N, N)), (4, 34)), -1, 1); cr = np.exp(-(b / .13) ** 2)
save(.56 - .26 * cr + .12 * norm(G(rg.standard_normal((N, N)), 2), -1, 1), 'Bark')
# rock: blotches, strata and painted cracks
f, f2 = fbm(seed=5), fbm(seed=9, scales=(40, 20, 10, 5)); ridge = np.exp(-((f2 - .5) / .012) ** 2)
save(.5 + .16 * (f - .5) * 2 + .06 * np.sin(y / N * 2 * math.pi * 9 + f * 9) - .12 * ridge, 'Rock')
save(.5 + .07 * (fbm(seed=12, scales=(30, 12, 5, 2)) - .5) * 2, 'Paint')
save(.5 + .05 * np.sin(x / N * 2 * math.pi * 64) * .7 + .05 * np.sin(y / N * 2 * math.pi * 64) * .7 + .06 * (fbm(seed=13) - .5), 'Cloth')
# hay: thousands of straws
HN = 2048
im = Image.new('L', (HN, HN), 84); d = ImageDraw.Draw(im); r = random.Random(1)
for i in range(15000):
    a = r.gauss(0, .34) + (math.pi / 2 if r.random() < .06 else 0); L = r.uniform(70, 230); px, py = r.uniform(0, HN), r.uniform(0, HN); v = int(r.uniform(92, 182) * (.62 + .38 * i / 15000) + 8); wd = r.choice((4, 5, 6, 8))
    for ox in (-HN, 0, HN):
        for oy in (-HN, 0, HN):
            if -240 < px + ox < HN + 240 and -240 < py + oy < HN + 240:
                e = (px + ox + math.cos(a) * L, py + oy + math.sin(a) * L); d.line([(px + ox, py + oy + wd * .7), (e[0], e[1] + wd * .7)], fill=int(v * .62), width=wd); d.line([(px + ox, py + oy), e], fill=v, width=wd)
im = im.resize((HN // 2, HN // 2), Image.LANCZOS)
save(np.asarray(im) / 255., 'Hay')
# ground: R grass strokes, G soil, B path stones, A sand ripples
M = 1024
im = Image.new('L', (M, M), 118); d = ImageDraw.Draw(im)
for i in range(26000):
    px, py = r.uniform(0, M), r.uniform(0, M); a = -math.pi / 2 + r.gauss(0, .5); L = r.uniform(7, 20); v = int(r.gauss(128, 26))
    for ox in (-M, 0, M):
        if -30 < px + ox < M + 30: d.line([(px + ox, py), (px + ox + math.cos(a) * L, py + math.sin(a) * L)], fill=v, width=r.choice((2, 3)))
gr = G(np.asarray(im) / 255., 1.1) * .65 + fbm(M, seed=20, scales=(90, 45, 20)) * .35
so = .42 + .28 * (fbm(M, seed=21, scales=(60, 24, 10, 4, 2)) - .5) * 1.6 + .08
pts = rg.uniform(0, M, (240, 2)); yy, xx = np.mgrid[0:M, 0:M]
wx, wy = (fbm(M, seed=30) - .5) * 46, (fbm(M, seed=31) - .5) * 46
d1 = np.full((M, M), 1e9); d2 = d1.copy(); idx = np.zeros((M, M), int)
for i, (px, py) in enumerate(pts):
    dx = np.abs(xx + wx - px); dy = np.abs(yy + wy - py); dx = np.minimum(dx, M - dx); dy = np.minimum(dy, M - dy); dd = np.hypot(dx, dy)
    n = dd < d1; d2 = np.where(n, d1, np.minimum(d2, dd)); idx = np.where(n, i, idx); d1 = np.where(n, dd, d1)
e = np.clip((d2 - d1) / 13, 0, 1); tone = rg.uniform(.46, .62, 240)[idx]; show = (rg.random(240) < .5)[idx]
pa = np.where(show, .40 * (1 - e) + tone * e, .46) + .08 * (fbm(M, seed=32, scales=(30, 8, 3)) - .5)
# scatter small pebbles on the soil
im = Image.fromarray((np.clip(so, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
for i in range(420):
    px, py, q = r.uniform(8, M - 8), r.uniform(8, M - 8), r.uniform(1.5, 6); v = int(r.uniform(128, 178)); d.ellipse((px - q * 1.3, py - q + 2, px + q * 1.3, py + q + 2), fill=78); d.ellipse((px - q * 1.3, py - q, px + q * 1.3, py + q), fill=v)
so = G(np.asarray(im) / 255., .7)
sa = .5 + .07 * np.sin(yy / M * 2 * math.pi * 26 + (fbm(M, seed=33) - .5) * 16) + .08 * (fbm(M, seed=34) - .5)
save(np.stack([gr, so, pa, sa], -1), 'Ground')
save(np.stack([fbm(seed=40), fbm(seed=41, scales=(30, 15, 7, 3)), fbm(seed=42, scales=(16, 8, 4, 2)), fbm(seed=43, scales=(80, 40))], -1), 'Noise')

# leaf cluster (RGB shade, A cut-out)
K = 4; S = 256 * K
col, al = Image.new('L', (S, S), 120), Image.new('L', (S, S), 0); dc, da = ImageDraw.Draw(col), ImageDraw.Draw(al); r = random.Random(8)
ls = []
for i in range(120):
    a = r.uniform(0, 6.283); q = 100 * math.sqrt(r.random()); ls.append((q, a))
for i, (q, a) in enumerate(sorted(ls, key=lambda t: -t[0])):
    cx, cy = S / 2 + math.cos(a) * q * K, S / 2 + math.sin(a) * q * K; b_ = a + r.gauss(0, .6); L, Wd = r.uniform(15, 25) * K, r.uniform(6.5, 10) * K
    p = []
    for k in range(17):
        t = k / 16; w_ = math.sin(t ** .8 * math.pi) * Wd; p.append((t * 2 - 1, w_))
    P = [(cx + math.cos(b_) * u * L - math.sin(b_) * v, cy + math.sin(b_) * u * L + math.cos(b_) * v) for u, v in p] + [(cx + math.cos(b_) * u * L + math.sin(b_) * v, cy + math.sin(b_) * u * L - math.cos(b_) * v) for u, v in p[::-1]]
    v = int(88 + 92 * i / 120 + r.uniform(-16, 16)); dc.polygon(P, fill=v); da.polygon(P, fill=255)
    dc.line([(cx - math.cos(b_) * L, cy - math.sin(b_) * L), (cx + math.cos(b_) * L * .8, cy + math.sin(b_) * L * .8)], fill=max(0, v - 26), width=K * 1)
c = np.asarray(col.resize((256, 256), Image.LANCZOS)); a = np.asarray(al.resize((256, 256), Image.LANCZOS)); Image.fromarray(np.dstack([c, c, c, a])).save(T + 'Leaves.png')
# soft round particle, smoke puff, swirl streak, spark
yy, xx = np.mgrid[-1:1:128j, -1:1:128j]; rr = np.hypot(xx, yy)
def part(a, n): v = (np.clip(a, 0, 1) * 255).astype(np.uint8); Image.fromarray(np.dstack([np.full_like(v, 255)] * 3 + [v])).save(T + n + '.png')
part(np.clip(1 - rr, 0, 1) ** 1.6, 'P_Soft'); part((rr < .86) * 1.0, 'P_Disc'); nn = fbm(128, seed=50, scales=(14, 7, 3)); part(np.clip((1 - rr) * 2.4 + (nn - .6) * 1.6, 0, 1) * (rr < 1), 'P_Puff')
ang = np.arctan2(yy, xx); part(np.clip(1 - np.abs(((ang / 6.283 * 3 + rr * 1.7) % 1) - .5) * 6 * (.4 + rr), 0, 1) * np.clip((1 - rr) * 4, 0, 1) * (rr > .25), 'P_Swirl'); part(np.clip(1 - (np.abs(xx) ** .55 + np.abs(yy) ** .55), 0, 1) ** .6, 'P_Star')

# --- glyph icons ---------------------------------------------------------------------------------
import resvg_py
ST = 'fill="none" stroke="#fff" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"'
g = dict(
    hold='<path d="M9 11V5.5a1.8 1.8 0 0 1 3.6 0V11l5 1.2a2 2 0 0 1 1.5 2.3L18 20H10l-4.2-5.2a1.7 1.7 0 0 1 2.5-2.2z" fill="#fff"/><path d="M6 6a5 5 0 0 1 9.600 0" %s/>' % ST,
    power='<path d="M12 1.500l2.600 6.300 6.300-2.500-2.500 6.300 5 2.400-5 2.400 1.200 5.300-5.200-2-2.400 3-2.400-3-5.200 2 1.200-5.300-5-2.400 5-2.400-2.500-6.300 6.300 2.500z" fill="#fff"/>',
    speed='<circle cx="12" cy="14" r="7.500" %s/><path d="M12 14l3-3.500M12 6.500V3M9.500 2.500h5" %s/>' % (ST, ST),
    multi='<circle cx="12" cy="7" r="3.600" fill="#fff"/><circle cx="6.500" cy="16.500" r="3.600" fill="#fff"/><circle cx="17.500" cy="16.500" r="3.600" fill="#fff"/>',
    luck='<circle cx="12" cy="12" r="9" %s/><path d="M12 6.500l1.600 3.600 3.900.4-2.900 2.600.8 3.900-3.400-2-3.400 2 .8-3.900-2.900-2.600 3.900-.4z" fill="#fff"/>' % ST,
    capacity='<path d="M3 10h18l-2 10H5z" fill="#fff"/><circle cx="8" cy="7" r="2.600" fill="#fff"/><circle cx="16" cy="7" r="2.600" fill="#fff"/><circle cx="12" cy="5" r="2.600" fill="#fff"/>',
    sprint='<path d="M4 5l7 7-7 7M12 5l7 7-7 7" %s/>' % ST.replace('2.4', '3.2'),
    vision='<path d="M2 12s3.600-6.500 10-6.500S22 12 22 12s-3.600 6.500-10 6.500S2 12 2 12z" %s/><circle cx="12" cy="12" r="3.400" fill="#fff"/>' % ST,
    jump='<path d="M12 3v12M6 9l6-6 6 6M5 20.500h14" %s/>' % ST.replace('2.4', '3'),
    radius='<circle cx="12" cy="12" r="9.500" %s/><circle cx="12" cy="12" r="5" %s/><circle cx="12" cy="12" r="1.800" fill="#fff"/>' % (ST, ST),
    price='<path d="M3 3h9l9 9-9 9-9-9z" fill="#fff"/><circle cx="7.500" cy="7.500" r="1.800" fill="#000"/>',
    duration='<circle cx="12" cy="12" r="9.200" %s/><path d="M12 6.500V12l4 2.500" %s/>' % (ST, ST),
    refill='<path d="M12 2s7 8.200 7 13a7 7 0 0 1-14 0c0-4.800 7-13 7-13z" fill="#fff"/>',
    width='<path d="M2 12h20M6 7l-4.500 5L6 17M18 7l4.500 5L18 17" %s/>' % ST.replace('2.4', '3'),
    length='<path d="M12 2v20M7 6l5-4.500L17 6M7 18l5 4.500 5-4.500" %s/>' % ST.replace('2.4', '3'),
    toss='<path d="M3 18C5 8 13 6 19 9M14 4l5.500 5-6 4" %s/>' % ST.replace('2.4', '3'),
    accuracy='<circle cx="12" cy="12" r="7" %s/><path d="M12 1.500v6M12 16.500v6M1.500 12h6M16.500 12h6" %s/>' % (ST, ST),
    distance='<path d="M2 12h18M14 5.500l7 6.500-7 6.500" %s/>' % ST.replace('2.4', '3.2'),
    gather='<path d="M12 12L4 4M12 12l8-8M12 12l-8 8M12 12l8 8M12 12H12" %s/><circle cx="12" cy="12" r="4" fill="#fff"/>' % ST,
    bolt='<path d="M13.500 1.500L4 13.500h6.500L9 22.500l10-13h-7z" fill="#fff"/>',
    robots='<rect x="4" y="7" width="16" height="12" rx="3" fill="#fff"/><rect x="7.500" y="10.500" width="2.800" height="4" fill="#000"/><rect x="13.700" y="10.500" width="2.800" height="4" fill="#000"/><path d="M12 7V3" %s/>' % ST,
    soul='<path d="M12 1.500c1 5 6.500 7 6.500 13a6.500 6.500 0 0 1-13 0c0-3 1.600-4.500 2.800-6.500.5 2 1.300 2.700 2 3 .2-4 .5-6.500 1.700-9.500z" fill="#fff"/>',
    key='<circle cx="7.500" cy="8" r="4.500" %s/><path d="M11 11l9 9M16.500 16.500l3-3" %s/>' % (ST.replace('2.4', '3'), ST.replace('2.4', '3')),
    coin='<circle cx="12" cy="12" r="10" fill="#f5c22f"/><circle cx="12" cy="12" r="7.200" fill="#d9981c"/><path d="M12 7.500c3 0 4 1.900 4 3.500 0 2.200-2.600 4-4 6.500-1.400-2.500-4-4.300-4-6.500 0-1.600 1-3.500 4-3.500z" fill="#ffe58a"/>',
    beet='<path d="M12 9c4.500 0 6 2.600 6 5 0 3.200-4.600 4.600-6 9-1.400-4.400-6-5.800-6-9 0-2.400 1.500-5 6-5z" fill="#a3205a"/><path d="M12 9.500C11 6 8 5.500 5.500 2.500 10 2 12 4.500 12 6.500c0-2 2-4.500 6.500-4C16 5.500 13 6 12 9.500z" fill="#55a82c"/>',
    mandrake='<path d="M12 8c4.500 0 6 2.600 6 5 0 3.200-3 4-4 7l-2 3-2-3c-1-3-4-3.800-4-7 0-2.400 1.500-5 6-5z" fill="#c23a6b"/><circle cx="9.800" cy="12.500" r="1.200" fill="#fff"/><circle cx="14.200" cy="12.500" r="1.200" fill="#fff"/><circle cx="12" cy="16" r="1.300" fill="#2a0618"/><path d="M12 8.500C11 5 8 5 6 2c4.500-.5 6 2 6 4 0-2 1.500-4.500 6-4-2 3-5 3-6 6.500z" fill="#55a82c"/>',
    check='<path d="M4 12.500l5.500 5.500L20 6.500" %s/>' % ST.replace('2.4', '3.6'),
    lock='<rect x="4.500" y="10.500" width="15" height="11" rx="2.500" fill="#fff"/><path d="M8 10.500V7a4 4 0 0 1 8 0v3.500" %s/>' % ST.replace('2.4', '2.8'),
    propeller='<circle cx="12" cy="12" r="2.600" fill="#fff"/><path d="M12 10C9 8 8 4 12 1.500 16 4 15 8 12 10zM13.700 13c3.300-1.500 7.300-.2 7.500 4.300-4.300 1.700-7.200-1.100-7.500-4.300zM10.300 13c-.3 3.200-3.200 6-7.500 4.300.2-4.500 4.200-5.800 7.500-4.300z" fill="#fff"/>',
    person='<circle cx="12" cy="7" r="4.600" fill="#fff"/><path d="M3.500 21.500c0-5.500 3.500-8.500 8.500-8.500s8.500 3 8.500 8.500z" fill="#fff"/>',
    chute='<path d="M3 4h18l-3.500 6H6.500z" fill="#fff"/><path d="M7 11.500h10V19H7zM4.500 20.500h15" fill="#fff" %s/>' % 'stroke="#fff" stroke-width="2" stroke-linecap="round"',
    fountain='<path d="M3 13h18c0 4-3.500 6.500-9 6.500S3 17 3 13z" fill="#fff"/><path d="M12 11V4M8 7c0-3 4-3 4 0M16 7c0-3-4-3-4 0M8 21.500h8" %s/>' % ST,
    trophy='<path d="M6 2.500h12v7a6 6 0 0 1-12 0z" fill="#fff"/><path d="M6 5H2.500c0 4 1.500 5.500 4 5.500M18 5h3.500c0 4-1.500 5.500-4 5.500M12 15v4M7.500 21h9" %s/>' % ST,
    book='<path d="M12 5.500C9.500 3.500 6 3 2.500 3.500v15c3.500-.5 7 0 9.500 2 2.500-2 6-2.500 9.500-2v-15C18 3 14.500 3.500 12 5.500z" fill="#fff"/><path d="M12 6v13" stroke="#000" stroke-width="1.6"/>',
    gate='<path d="M2.500 21.500V6l3-3 3 3v1.500C10 9 14 9 15.500 7.500V6l3-3 3 3v15.500h-6V12h-7v9.500z" fill="#fff"/>',
    chest='<path d="M3 11V8.500A4.500 4.500 0 0 1 7.500 4h9A4.500 4.500 0 0 1 21 8.500V11zM3 12.800h6.500v3h5v-3H21V20H3z" fill="#fff"/>',
    well='<circle cx="12" cy="12" r="9.500" %s/><path d="M12 12c0-3 4-3 4 .5 0 4.500-8 5-8-.8 0-6 8.500-7 10.300-1.500" %s/>' % (ST, ST),
    stone='<path d="M6 21.500L4.500 9 9 2.500l6.500 1L19.500 10 18 21.500z" fill="#fff"/><path d="M11 7l-1.500 4 3.500 2-2 5" fill="none" stroke="#000" stroke-width="1.8"/>',
    lift='<path d="M4.500 2.500h15v19h-15z" %s/><path d="M12 6l3.500 4.500h-7zM12 18l3.500-4.500h-7z" fill="#fff"/>' % ST,
    star='<path d="M12 1.800l3.100 6.700 7.300.8-5.400 5 1.500 7.200L12 17.900l-6.500 3.600L7 14.300l-5.400-5 7.300-.8z" fill="#fff"/>',
    arrow='<path d="M12 2l7.500 19L12 16.500 4.500 21z" fill="#fff"/>',
    pause='<rect x="5.500" y="4" width="4.500" height="16" rx="1.600" fill="#fff"/><rect x="14" y="4" width="4.500" height="16" rx="1.600" fill="#fff"/>',
    map='<path d="M2.500 6L9 3l6 3 6.500-3v15L15 21l-6-3-6.500 3z" fill="#fff"/><path d="M9 3v15M15 6v15" stroke="#000" stroke-width="1.700"/>',
    gear='<g fill="#fff">' + ''.join(f'<rect x="10" y="1.200" width="4" height="6" rx="1.200" transform="rotate({k * 45} 12 12)"/>' for k in range(8)) + '<circle cx="12" cy="12" r="7.800"/></g><circle cx="12" cy="12" r="3.200" fill="#000"/>',
    play='<path d="M6.500 4v16a1.500 1.500 0 0 0 2.300 1.200l11.500-8a1.500 1.500 0 0 0 0-2.400l-11.500-8A1.500 1.500 0 0 0 6.500 4z" fill="#fff"/>',
    sprout='<path d="M12 21.500V11" %s/><path d="M12 14.500C12 9 8.500 6.500 2.500 6.500c0 5.500 3.500 8.500 9.500 8zM12 11.500C12 6.500 15.500 3 21.500 3c0 5.500-3.500 9-9.500 8.500z" fill="#fff"/>' % ST,
    farm='<path d="M2.500 10.500L12 2.500l9.500 8V21.500h-19z" fill="#fff"/><path d="M8 21.500v-8h8v8M8 13.500l8 8M16 13.500l-8 8" fill="none" stroke="#000" stroke-width="1.600"/>',
    again='<path d="M19.500 12a7.500 7.500 0 1 1-2.300-5.400" %s/><path d="M20.500 2.500v5.800h-5.800" %s/>' % (ST.replace('2.4', '3'), ST.replace('2.4', '3')),
    exit='<path d="M12.500 3.500H4.500v17h8" %s/><path d="M10 12h11M16.500 7.500L21 12l-4.500 4.500" %s/>' % (ST.replace('2.4', '3'), ST.replace('2.4', '3')),
    coffee='<path d="M3 9.500h14.500v6a5.500 5.500 0 0 1-5.500 5.500H8.500A5.500 5.500 0 0 1 3 15.500z" fill="#fff"/><path d="M17.500 11h1a2.700 2.700 0 0 1 0 5.400h-1.200M7.500 2.500c-1 1.200 1 2.300 0 3.700M12.500 2.500c-1 1.200 1 2.300 0 3.700" %s/>' % ST,
    home='<path d="M12 2.500L1.800 11.500H5V21h5.500v-6h3v6H19v-9.500h3.200z" fill="#fff"/>',
    help='<circle cx="12" cy="12" r="10" fill="#fff"/><path d="M8.800 9.500c0-4.300 6.600-4.300 6.600-.3 0 2.500-3.300 2.600-3.300 5M12.100 17.300v.3" fill="none" stroke="#000" stroke-width="2.400" stroke-linecap="round"/>',
    sound='<path d="M2.500 9v6h4.500l6 5V4l-6 5z" fill="#fff"/><path d="M16.500 8.500a5 5 0 0 1 0 7M19 5.500a9.200 9.200 0 0 1 0 13" %s/>' % ST,
    music='<circle cx="6.500" cy="18" r="3.500" fill="#fff"/><circle cx="17.500" cy="16" r="3.500" fill="#fff"/><path d="M9 18V5.500l11-2.500v13" %s/>' % ST,
    picture='<rect x="2" y="4" width="20" height="16" rx="3" fill="#fff"/><path d="M4.500 17l5-7 4 5.500 2.500-3 3.500 4.500z" fill="#000"/><circle cx="16.500" cy="8.500" r="1.700" fill="#000"/>',
    text='<path d="M3 5.500h12M9 5.500v14M14.500 11.500h7M18 11.500v8" %s/>' % ST.replace('2.4', '3'),
    window='<rect x="2" y="4" width="20" height="16" rx="3" fill="#fff"/><rect x="4.500" y="9" width="15" height="8.500" rx="1" fill="#000"/>',
    tools='<path d="M5 2.500v5.500c0 4.500 14 4.500 14 0V2.500M12 2.500V21.500" %s/>' % ST.replace('2.4', '3'),
)
for n, s in g.items():
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="128" height="128">{s}</svg>'
    out = resvg_py.svg_to_bytes(svg_string=svg)
    im = Image.open(io.BytesIO(bytes(out))).convert('RGBA')
    if '#000' in s:   # punch holes
        a = np.asarray(im).copy(); lum = a[..., :3].max(-1); a[..., 3] = np.minimum(a[..., 3], lum); a[..., :3] = 255; im = Image.fromarray(a)
    im.save(IC + n + '.png')
print('textures', len(os.listdir(T)), 'icons', len(os.listdir(IC)))

# ---- a single leaf for the dirt-and-leaf burst
_im = Image.new('L', (256, 256), 0); _d = __import__('PIL.ImageDraw', fromlist=['x']).Draw(_im)
_pts = [(128 + math.sin(t / 40 * math.pi) ** .8 * 58 * (1 - t / 90) * s, 16 + t / 40 * 224) for s, rng_ in ((1, range(41)), (-1, range(40, -1, -1))) for t in rng_]
_d.polygon(_pts, fill=255); _d.line([(128, 60), (128, 232)], fill=170, width=7)
part(np.asarray(_im.resize((128, 128), Image.LANCZOS)) / 255., 'P_Leaf')
