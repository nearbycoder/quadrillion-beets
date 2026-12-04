"""Beets in three levels of detail, plus every beet-shaped character."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *

ROOTC, ROOTL, ROOTD = hexc('8f1a4b'), hexc('c23a6b'), hexc('5e0f36')
STEM, LEAF, LEAFL, LEAFD = hexc('c21f5c'), hexc('3f9a2c'), hexc('7cc83c'), hexc('21691f')

BULB = [(0.0, .100), (.018, .098), (.034, .092), (.052, .096), (.078, .090), (.106, .074), (.130, .046), (.144, .010), (.146, -.030), (.138, -.072), (.120, -.114), (.094, -.152), (.066, -.184), (.042, -.214), (.025, -.246), (.014, -.284), (.007, -.326), (0, -.372)]


def rootcol(c, b):
    """Deep magenta with growth rings, a soil-brown crown and a pale root tip."""
    t = max(0, min(1, (c.y + .2) / .3))
    k = mixc(ROOTD, ROOTL, t * t * (3 - 2 * t))
    k = mixc(k, ROOTC, .30 + .22 * math.sin(c.y * 120 + math.sin(math.atan2(c.z, c.x) * 3) * .6))
    streak = noise.noise(Vector((math.atan2(c.z, c.x) * 2.2, c.y * 5, 3)))
    k = mixc(k, ROOTD, max(0, streak) * .45)
    k = mixc(k, hexc('8a6238'), .75 * max(0, min(1, (c.y - .078) / .02)))
    return mixc(k, hexc('e2a0b0'), .6 * max(0, min(1, (-.20 - c.y) / .1)))


def bulb(m, seg=12, prof=BULB, scale=(1, 1, 1), pos=(0, 0, 0), fn=rootcol, rot=(0, 0, 0), mat='Plant', exact=False):
    """Smooth when it can be. exact keeps the side count, for far-away beets."""
    n = seg if exact or seg <= 8 else max(seg, fine(.15 * max(scale)))
    if n <= 8 and prof is BULB: prof = [(0, .095), (.07, .088), (.13, .045), (.145, -.03), (.112, -.12), (.05, -.2), (.015, -.27), (0, -.36)]
    m.lathe(prof, ROOTC, mat, seg=n, colorfn=fn, vary=0, scale=scale, pos=pos, rot=rot, exact=True)


def leaf(m, ang, tilt, L, W, n=5, curl=.5, pos=(0, .085, 0), seed=0, mat='Plant', stalk=.42, green=1.0, across=2):
    """One beet leaf: magenta stalk that becomes a magenta midrib in a ruffled green blade with red side veins."""
    r = random.Random(seed)
    verts, faces, cols = [], [], []
    y, o, t = 0.0, 0.0, tilt
    ca, sa = math.cos(ang), math.sin(ang)
    ss = [i / across for i in range(-across, across + 1)]
    ph = r.uniform(0, 6.28)
    for i in range(n + 1):
        f = i / n
        g = max(0, (f - stalk) / (1 - stalk))
        if f <= stalk:
            w = W * (.055 - .015 * f / stalk)
        else:
            w = W * (.10 + .90 * math.sin(min(1, g * 1.02) ** .62 * math.pi)) * .5
            if i == n: w = W * .03
        up = w * .42
        for s in ss:
            a = abs(s)
            ruff = math.sin(g * 15 + ph + (2 if s > 0 else 0)) * .16 * w * a * a if g > 0 and i < n else 0
            px, pz = o * ca - s * w * sa, o * sa + s * w * ca
            verts.append((px + pos[0], y + (a ** 1.5 * up + ruff) * math.cos(t) + pos[1], pz + pos[2]))
            k = mixc(LEAFD, LEAFL, min(1, .12 + f * .62 + .30 * a * a))
            if across > 2 and 0 < a < 1 and i % 2 == 0: k = mixc(k, STEM, .38 * (1 - a) + .1)
            if s == 0 and f < .9: k = mixc(STEM, k, max(0, g - .55) * 1.6)
            if f <= stalk: k = mixc(STEM, hexc('e85a8c'), .45 * (1 - a))
            cols.append(tuple(c * (1 if f <= stalk or s == 0 else green) for c in k))
        step = L / n
        y += math.cos(t) * step
        o += math.sin(t) * step
        t += curl / n * (1 + f)
    c_ = len(ss)
    for i in range(n):
        for s in range(c_ - 1):
            a = i * c_ + s
            faces.append((a, a + 1, a + c_ + 1, a + c_))
    look = {tuple(round(x, 4) for x in v): c for v, c in zip(verts, cols)}
    m.poly(verts, faces, LEAF, mat, recalc=False, vary=0,
           colorfn=lambda c, b: look.get(tuple(round(x, 4) for x in c), b))


def greens(m, n=7, n2=5, L=.5, W=.2, seg=5, pos=(0, .085, 0), seed=3, mat='Plant', spread=1.0, across=None):
    r = random.Random(seed)
    if across is None: seg, across = max(seg, 9), 3
    for i in range(n):
        a = i * 2.39996 + r.uniform(-.25, .25)
        inner = i < n // 3
        leaf(m, a, (.1 if inner else .38) * spread + r.uniform(-.05, .08), L * r.uniform(.85, 1.1) * (1.05 if inner else 1),
             W * r.uniform(.85, 1.15), seg, .55 if inner else .95, pos, seed * 10 + i, mat, across=across)


def wind(c):
    return max(0, min(1, (c.y - .08) / .5))


def beet(name, seg, n, lseg, L, W, prof=BULB, across=1, roots=0):
    m = Model(name, 'Beets', ao=0, angle=80)
    m.alphafn = wind
    bulb(m, seg, prof, exact=True)
    r = random.Random(5)
    for i in range(roots):      # fine side roots
        a, y = i * 2.4 + .4, -.17 - i * .035
        q = .075 + (y + .17) * .4
        m.tube([(math.cos(a) * q * .7, y, math.sin(a) * q * .7), (math.cos(a) * (q + .05), y - .03, math.sin(a) * (q + .05)), (math.cos(a + .3) * (q + .08), y - .085, math.sin(a + .3) * (q + .08))], [.007, .004, .001], 'c98098', 'Plant', 4, exact=True, vary=0)
    greens(m, n, 0, L, W, lseg, across=across)
    return m


def face(m, y, z, s=1.0, mood='happy', mat='Paint', cheeks=True):
    """Cute glossy face pushed onto +Z."""
    for sx in (-1, 1):
        x = sx * .052 * s
        m.ball(.0295 * s, '3a0a1e', mat, (x, y, z - .003 * s), scale=(1, 1.24, .46), vary=0)
        m.ball(.027 * s, 'fffdf8', 'Glaze', (x, y, z), scale=(1, 1.25, .5), vary=0)
        m.ball(.0165 * s, '1a0f1e', 'Glaze', (x - sx * .004 * s, y - .002 * s, z + .0085 * s), scale=(1, 1.3, .42), vary=0)
        m.ball(.0058 * s, 'ffffff', 'Emit', (x - sx * .004 * s + .005 * s, y + .009 * s, z + .0148 * s), scale=(1, 1.2, .5), vary=0)
        if mood == 'angry':
            m.tube([(x - .026 * s, y + (.044 if sx < 0 else .022) * s, z + .012 * s), (x, y + .038 * s, z + .016 * s), (x + .026 * s, y + (.022 if sx < 0 else .044) * s, z + .012 * s)], [.005 * s, .0085 * s, .005 * s], '3a0a1e', mat, 8, curve=3, vary=0)
        elif cheeks:
            m.ball(.017 * s, 'f0709a', mat, (sx * .088 * s, y - .034 * s, z - .012 * s), scale=(1, .66, .4), vary=0)
    if mood == 'scream':
        m.ball(.036 * s, '4a0a26', mat, (0, y - .064 * s, z - .001 * s), scale=(.86, 1.15, .5), vary=0)
        m.ball(.020 * s, 'e8607c', mat, (0, y - .083 * s, z + .006 * s), scale=(1, .6, .5), vary=0)
    else:
        m.tube([(-.026 * s, y - .038 * s, z + .010 * s), (-.013 * s, y - .050 * s, z + .015 * s), (.013 * s, y - .050 * s, z + .015 * s), (.026 * s, y - .038 * s, z + .010 * s)], [.004 * s, .0055 * s, .0055 * s, .004 * s], '3a0a1e', mat, 8, curve=4, vary=0)


def build():
    beet('Beet_LOD0', 22, 9, 9, .52, .27, across=3, roots=3)
    beet('Beet_LOD1', 12, 8, 5, .52, .26, [(0, .098), (.055, .094), (.112, .068), (.143, .01), (.135, -.08), (.086, -.162), (.035, -.228), (.012, -.295), (0, -.37)])
    beet('Beet_LOD2', 7, 6, 3, .52, .28, [(0, .09), (.1, .078), (.145, -.01), (.1, -.13), (.02, -.26), (0, -.36)])
    beet('Beet_LOD3', 4, 4, 2, .52, .36, [(0, .09), (.14, .0), (0, -.3)])

    # Mandrake: a beet that really would rather not be picked.
    def skin(dy, hi=.13):
        return lambda c, b: mixc(rootcol(Vector((c.x * .8, (c.y - dy) * .9, c.z * .8)), b), hexc('e0608c'), hi)
    m = Model('Mandrake', 'Beets', angle=80)
    m.blend([('ball', (0, .44, 0), .165, (1, .95, .95)), ('ball', (0, .34, 0), .125), ('limb', [(0, .3, 0), (0, .2, 0), (.01, .13, -.02)], [.075, .03, .006])], ROOTC, voxel=.011, smooth=6, tris=1800, colorfn=skin(.42))
    greens(m, 8, 0, .42, .18, 8, (0, .57, 0), 5, 'Leafy', .9)
    m.lathe([(0, .02), (.03, .016), (.045, 0)], '8a6238', 'Paint', (0, .585, 0))
    face(m, .45, .156, 1.3, 'scream')
    for s, nm in ((-1, 'LegL'), (1, 'LegR')):
        p = m.part(nm, (s * .07, .26, 0))
        p.blend([('limb', [(s * .065, .30, 0), (s * .085, .18, .01), (s * .082, .07, 0)], [.042, .027, .026]), ('ball', (s * .085, .035, .025), .038, (.95, .75, 1.5))], ROOTC, voxel=.006, colorfn=lambda c, b: mixc(hexc('a8285a'), hexc('7a1240'), max(0, min(1, (.2 - c.y) / .2))))
    for s, nm in ((-1, 'ArmL'), (1, 'ArmR')):
        p = m.part(nm, (s * .16, .42, 0))
        p.blend([('limb', [(s * .13, .42, 0), (s * .24, .49, .02), (s * .30, .61, .03)], [.032, .022, .019]), ('ball', (s * .302, .625, .03), .03)] +
                [('limb', [(s * .302, .63, .03), (s * (.302 + k * .030), .668, .032), (s * (.302 + k * .042), .70, .032)], [.014, .012, .010]) for k in (-1, 0, 1)], ROOTC, voxel=.005, smooth=2, colorfn=lambda c, b: mixc(hexc('a8285a'), hexc('d65a8a'), max(0, min(1, (c.y - .45) / .25))))

    # Boom beet: swollen, cracked, glowing, on a short fuse.
    m = Model('BoomBeet', 'Beets', angle=80)
    def hot(c, b):
        n = noise.noise(Vector((c.x * 14, c.y * 14, c.z * 14)))
        return mixc(mixc(hexc('2b0b16'), hexc('6b1230'), .5 + n), hexc('b8401e'), max(0, min(1, (-c.y - .02) / .25)) * .5)
    bulb(m, 32, scale=(1.5, 1.2, 1.5), pos=(0, .18, 0), fn=hot, mat='Glaze')
    r = random.Random(4)
    for i in range(7):
        a = 2.3 + i / 6 * 4.85
        pts = []
        for j in range(6):
            y = .265 - j * .052
            u = (y - .18) / 1.2
            rr = 1.5 * next((r0 + (r1 - r0) * (y0 - u) / (y0 - y1) for (r0, y0), (r1, y1) in zip(BULB[4:], BULB[5:]) if y1 <= u <= y0), .07) + .001
            aa = a + (-1) ** j * r.uniform(.03, .13)
            pts.append((rr * math.cos(aa), y, rr * math.sin(aa)))
        m.tube(pts, [.003, .009, .0105, .009, .007, .002], 'ff8a1e', 'Emit', 6, vary=0)
    m.cyl(.04, .05, '4a4d57', 'Metal', (0, .31, 0), bevel=.008)
    m.tube([(0, .32, 0), (.02, .38, .01), (-.02, .44, .02), (.03, .5, 0)], .0125, 'd8c49a', 'Cloth', 10, curve=4)
    m.ball(.026, 'ffe27a', 'Emit', (.03, .515, 0), vary=0)
    for k in range(6):
        a = k * 1.047; m.tube([(.03 + math.cos(a) * .02, .515, math.sin(a) * .02), (.03 + math.cos(a) * .055, .53 + .02 * (k % 2), math.sin(a) * .055)], [.007, .001], 'ffb33a', 'Emit', 5, vary=0)
    face(m, .2, .213, 1.4, 'angry')

    # Giant beet (the one stuck in the rock on the little island).
    m = Model('GiantBeet', 'Beets', angle=80)
    bulb(m, 48, scale=(10, 11, 10), mat='Paint')
    greens(m, 12, 0, 5.5, 2.6, 14, (0, .95, 0), 8, 'Leafy', across=4)

    figurines()

    # Crate contents.
    m = Model('BeetPile', 'Beets', angle=80)
    r = random.Random(11)
    for ix in range(5):
        for iz in range(4):
            bulb(m, 14, pos=(-.3 + ix * .15 + r.uniform(-.03, .03), r.uniform(-.02, .05), -.2 + iz * .135), rot=(r.uniform(40, 120), r.uniform(0, 360), 0), scale=(.8, .8, .8), mat='Paint', exact=True)


def figurines():
    """Ten collectable beets in silly outfits, each on a brass-rimmed wooden base."""
    def fig(name, body=None, mood='happy', arms=True, leaves=False, mat='Paint'):
        m = Model('Fig_' + name, 'Figurines', angle=70, aodist=.12)
        m.lathe([(0, 0), (.135, 0), (.14, .006), (.136, .016), (.128, .022), (.128, .03), (0, .03)], '7a4c2a', 'Wood')
        m.torus(.131, .0055, 'f2c230', 'Metal', (0, .024, 0), seg=40, rs=8)
        c0 = hexc(body) if body else None
        fn = (lambda c, b: mixc(mixc(c0, (0, 0, 0), .28), tuple(min(1, x * 1.25 + .04) for x in c0), max(0, min(1, (c.y - .04) / .22)))) if body else (lambda c, b: mixc(rootcol(Vector((c.x, (c.y - .178) * .9, c.z)), b), hexc('e0608c'), .15))
        sh = [('ball', (0, .165, 0), .138, (1.03, .98, 1.0)), ('ball', (0, .10, 0), .105)]
        if arms:
            for s in (-1, 1): sh += [('limb', [(s * .12, .165, .01), (s * .170, .135, .035), (s * .158, .105, .085)], [.021, .017, .016]), ('ball', (s * .155, .104, .092), .022)]
        for s in (-1, 1): sh.append(('ball', (s * .055, .042, .05), .036, (1, .55, 1.35)))
        m.blend(sh, ROOTC, mat, voxel=.007, smooth=4, tris=1800, colorfn=fn)
        face(m, .19, .134, 1.12, mood)
        if leaves: greens(m, 7, 0, .2, .085, 7, (0, .292, 0), 9, 'Leafy')
        return m
    ring = lambda n, R, o=0: [(math.cos(i / n * 6.283 + o) * R, math.sin(i / n * 6.283 + o) * R) for i in range(n)]
    top = .272

    m = fig('Farmer')
    m.lathe([(0, .095), (.055, .094), (.078, .085), (.086, .06), (.088, .012), (.10, .003), (.15, -.004), (.168, .004), (.166, .010), (.12, .010), (0, .004)], 'e6bb62', 'Hay', (0, top, 0), (-5, 0, 4))
    m.lathe([(.0885, .012), (.0905, .014), (.0895, .032), (.087, .034)], 'b5342c', 'Cloth', (0, top, 0), (-5, 0, 4))
    m.tube([(.10, .168, .105), (.135, .21, .16), (.15, .235, .19)], .0035, 'cfa64a', 'Hay', 6)
    m.tube([(-.075, .098, .112), (0, .082, .140), (.075, .098, .112)], .012, 'd8342c', 'Cloth', 10, curve=4); m.blend([('ball', (0, .07, .143), .02, (1.2, 1, .4))], 'd8342c', 'Cloth', voxel=.004, tris=150)

    m = fig('King')
    m.lathe([(.074, 0), (.079, .004), (.079, .014), (.075, .018), (.077, .046), (.071, .046), (.069, .004)], 'f2c230', 'Metal', (0, top - .004, 0))
    for i, (x, z) in enumerate(ring(5, .074, .3)):
        m.lathe([(.017, 0), (.011, .022), (.004, .046), (0, .05)], 'f2c230', 'Metal', (x, top + .036, z)); m.ball(.010, 'e0304a', 'Glaze', (x, top + .09, z)); m.ball(.008, ('3a7ae0', '35b56a')[i % 2], 'Glaze', (x * 1.06, top + .022, z * 1.06))
    m.ball(.062, 'a3205a', 'Cloth', (0, top + .022, 0), scale=(1, .72, 1))
    m.blend([('limb', [(-.11, .235, -.07), (0, .245, -.135), (.11, .235, -.07)], [.02, .026, .02]), ('limb', [(0, .22, -.14), (0, .12, -.165), (0, .045, -.17)], [.05, .075, .08])], 'b5243c', 'Cloth', voxel=.008, colorfn=lambda c, b: hexc('f6efe2') if c.y > .222 else hexc('b5243c'))

    m = fig('Wizard')
    m.lathe([(0, .25), (.010, .235), (.022, .19), (.040, .13), (.062, .07), (.082, .022), (.094, .008), (.145, -.006), (.166, .0), (.164, .007), (.10, .016), (0, .01)], '4348b8', 'Cloth', (0, top, 0), (-6, 0, 7), colorfn=lambda c, b: mixc(b, hexc('6a50d8'), max(0, min(1, c.y / .25))))
    m.lathe([(.0835, .022), (.0855, .024), (.078, .04), (.076, .04)], 'f2c230', 'Cloth', (0, top, 0), (-6, 0, 7))
    for x, y, z in ((-.02, .09, .058), (.034, .065, .062), (-.004, .145, .034)): m.prism([(math.sin(k * .6283) * (.012 if k % 2 == 0 else .005), math.cos(k * .6283) * (.012 if k % 2 == 0 else .005)) for k in range(10)], .005, 'ffe066', 'Emit', (x - .012, top + y, z + .012), (-22, 0, 7), vary=0)
    m.blend([('ball', (0, .105, .135), .04, (1.1, 1, .5)), ('limb', [(0, .1, .14), (0, .065, .15), (.006, .035, .145)], [.034, .022, .006])], 'f4f1ea', 'Cloth', voxel=.005)
    m.tube([(.162, .035, .105), (.158, .2, .10), (.155, .27, .098)], .007, '7a4c2a', 'Wood', 8); m.ball(.018, '7fe0ff', 'Emit', (.155, .285, .098))

    m = fig('Pirate')
    m.blend([('ball', (0, top + .01, 0), .085, (1, .75, .95)), ('limb', [(-.135, top + .028, .03), (-.06, top + .055, .085), (0, top + .075, .095), (.06, top + .055, .085), (.135, top + .028, .03)], [.016, .02, .022, .02, .016]), ('limb', [(-.135, top + .028, .03), (-.05, top + .03, -.07), (.05, top + .03, -.07), (.135, top + .028, .03)], [.016, .022, .022, .016])], '2a2a34', 'Cloth', voxel=.007)
    m.tube([(-.138, top + .038, .034), (-.06, top + .072, .096), (0, top + .096, .106), (.06, top + .072, .096), (.138, top + .038, .034)], .0045, 'f2c230', 'Metal', 8, curve=5)
    m.ball(.016, 'fffdf4', 'Paint', (0, top + .058, .114), scale=(1, 1, .5)); m.ball(.009, 'fffdf4', 'Paint', (0, top + .042, .114), scale=(1, .8, .5))
    for s in (-1, 1): m.ball(.004, '16161c', 'Paint', (s * .006, top + .058, .122)); m.tube([(-s * .018, top + .032, .112), (s * .018, top + .046, .112)], .0035, 'fffdf4', 'Paint', 6)
    m.ball(.037, '16161c', 'Cloth', (-.058, .19, .139), scale=(1, 1.1, .5)); m.tube([(-.095, .20, .115), (-.02, .235, .128), (.07, .258, .10)], .0035, '16161c', 'Cloth', 6, curve=4)
    m.torus(.014, .003, 'f2c230', 'Metal', (.142, .15, .03), (90, 0, 0), seg=16, rs=6)

    m = fig('Chef')
    m.lathe([(.072, 0), (.076, .004), (.077, .05), (.073, .054), (0, .054)], 'fbf8f0', 'Cloth', (0, top - .006, 0))
    m.blend([('ball', (x, top + .082, z), .050) for x, z in ring(7, .052)] + [('ball', (0, top + .10, 0), .06)], 'fbf8f0', 'Cloth', voxel=.006, smooth=2)
    m.tube([(-.05, .108, .125), (0, .088, .143), (.05, .108, .125)], .012, 'd8342c', 'Cloth', 10, curve=4); m.tube([(0, .09, .143), (.016, .06, .15)], [.011, .003], 'd8342c', 'Cloth', 8); m.tube([(0, .09, .143), (-.018, .062, .148)], [.011, .003], 'd8342c', 'Cloth', 8)
    m.tube([(.158, .105, .09), (.185, .20, .12)], .0055, '7a4c2a', 'Wood', 8); m.blend([('ball', (.192, .225, .128), .026, (1, 1.2, .55))], 'a9b0ba', 'Metal', voxel=.004)

    m = fig('Viking')
    m.lathe([(0, .098), (.04, .092), (.076, .068), (.096, .03), (.099, .004), (.095, 0)], 'a2a9b4', 'Metal', (0, top - .026, 0)); m.torus(.098, .0085, 'd9a441', 'Metal', (0, top - .02, 0), seg=36, rs=10)
    for k in range(2): m.tube([(math.cos(t) * .0985 * (k == 0), top - .022 + math.sin(t) * .096, math.cos(t) * .0985 * (k == 1)) for t in [i / 10 * math.pi for i in range(11)]], .006, 'd9a441', 'Metal', 8)
    for s in (-1, 1): m.tube([(s * .09, top + .004, 0), (s * .145, top + .018, 0), (s * .172, top + .06, .004), (s * .168, top + .11, .010)], [.026, .021, .013, .002], 'f2e9cf', 'Glaze', 14, curve=5); m.torus(.026, .0055, 'd9a441', 'Metal', (s * .098, top + .006, 0), (0, 0, 90), seg=20, rs=8)
    m.blend([('ball', (0, .105, .128), .05, (1.5, .75, .45)), ('limb', [(0, .10, .136), (0, .07, .146), (.004, .035, .142)], [.045, .03, .006]), ('limb', [(0, .132, .140), (.045, .126, .134), (.08, .138, .115)], [.015, .014, .004]), ('limb', [(0, .132, .140), (-.045, .126, .134), (-.08, .138, .115)], [.015, .014, .004])], 'e08a2e', 'Cloth', voxel=.005)

    m = fig('Astronaut', None)
    m.ball(.172, 'dff2fa', 'Glass', (0, .205, 0), sub=4)
    m.lathe([(.150, 0), (.162, .005), (.165, .016), (.160, .028), (.148, .032)], 'f2f2f4', 'Paint', (0, .088, 0)); m.torus(.163, .006, 'e07b28', 'Paint', (0, .104, 0), seg=40, rs=8)
    m.box((.14, .16, .06), 'f2f2f4', 'Paint', (0, .17, -.185), bevel=.018, seg=3)
    for s in (-1, 1): m.cyl(.022, .12, 'a9b0ba', 'Metal', (s * .038, .17, -.225), bevel=.008)
    m.tube([(.06, .36, -.04), (.07, .43, -.045)], .004, 'a9b0ba', 'Metal', 8); m.ball(.012, 'ff3a3a', 'Emit', (.07, .437, -.045))

    m = fig('Ninja', None, 'angry')
    m.lathe([(.1405, .012), (.1485, .026), (.1490, .052), (.139, .078), (.112, .110), (.068, .134), (0, .144)], '26262f', 'Cloth', (0, .163, 0)); m.lathe([(.1445, -.052), (.1500, -.030), (.1485, -.012), (.1445, -.010)], '26262f', 'Cloth', (0, .163, 0))
    m.torus(.1495, .0085, 'c22a3a', 'Cloth', (0, .232, 0), seg=40, rs=8, scale=(.965, 1.5, .965))
    for s in (-1, 1): m.tube([(0, .232, -.142), (s * .03, .215, -.185), (s * .05, .175, -.215), (s * .075, .165, -.25)], [.008, .012, .012, .004], 'c22a3a', 'Cloth', 8, flat=.35, curve=4)
    m.tube([(.10, .06, -.12), (-.12, .34, -.145)], .0075, 'b8bec8', 'Metal', 8); m.tube([(-.095, .308, -.1425), (-.13, .353, -.146)], .0105, '3a1a1e', 'Cloth', 10)

    m = fig('Cactus', '4da552')
    for i in range(54):
        y = 1 - 2 * (i + .5) / 54; a = i * 2.39996; q = math.sqrt(1 - y * y)
        x_, z_ = math.cos(a) * q, math.sin(a) * q
        if y < -.5 or z_ > .5 and y < .6: continue
        m.tube([(x_ * .134, .165 + y * .13, z_ * .132), (x_ * .163, .165 + y * .158, z_ * .160)], [.0034, .0008], 'fbf6dc', 'Paint', 5, exact=True, vary=0)
    for k in range(8): a = k / 8 * 6.283; m.ball(.022, 'f06aa8', 'Paint', (math.cos(a) * .026, top + .036, math.sin(a) * .026), scale=(1, .5, 1))
    m.ball(.015, 'ffe066', 'Paint', (0, top + .043, 0)); m.lathe([(.145, .0), (.155, .008), (.155, .03), (.142, .032), (.135, .012)], 'c96a3a', 'Paint', (0, .028, 0))

    m = fig('Golden', 'f0a81e', leaves=True, mat='Metal')


if __name__ == '__main__':
    reset(); build()
    finish_all(os.path.join(ROOT, 'blender', 'beets.blend'), sys.argv[-1] if sys.argv[-1].endswith('.png') else None)
