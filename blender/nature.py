"""Trees, rocks, cliffs, grass and flowers."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *

BARK, BARKD = '7d5a3c', '4d3625'


def tree(name, h, blobs, count, card, c1, c2, seed, r=.32, lean=.4, branches=4):
    m = Model(name, 'Nature', ao=0, angle=80)
    rg = random.Random(seed)
    pts, x, z = [], 0, 0
    for i in range(7):
        t = i / 6
        pts.append((x, t * h, z))
        x += rg.uniform(-.5, .5) * lean
        z += rg.uniform(-.5, .5) * lean
    rad = [r * (1.75 if i == 0 else 1.15 if i == 1 else 1 - i * .11) for i in range(7)]
    grad = lambda c, b: mixc(hexc(BARKD), b, max(.25, min(1, c.y / (h * .8))))
    m.tube(pts, rad, BARK, 'Bark', 10, colorfn=grad)
    for i in range(6):
        a = i / 6 * 6.283 + rg.uniform(-.3, .3)
        m.tube([(math.cos(a) * r * .5, r * 1.6, math.sin(a) * r * .5), (math.cos(a) * r * 1.5, r * .5, math.sin(a) * r * 1.5), (math.cos(a) * r * 2.8, -.12, math.sin(a) * r * 2.8)], [r * .5, r * .42, r * .12], BARK, 'Bark', 6, colorfn=grad)
    for i, (c, R) in enumerate(blobs[:branches]):
        s = Vector(pts[3 + i % 3])
        e = Vector(c)
        mid = (s + e) / 2 + Vector((0, -.3 * R * .4, 0))
        m.tube([s, mid, s.lerp(e, .9)], [r * .5, r * .33, r * .1], BARK, 'Bark', 7, colorfn=grad)
    m.cards(blobs, count, card, c1, c2, seed=seed)
    return m


def build():
    G1, G2 = '3d8f22', '9ad93a'
    tree('TreeA', 4.2, [((-1.6, 4.6, .3), 1.7), ((1.5, 4.9, -.5), 1.8), ((.1, 5.6, 1.3), 1.7), ((0, 6.6, -.2), 1.9), ((-.4, 5.0, -1.6), 1.6)], 430, 1.5, G1, G2, 3)
    tree('TreeB', 3.4, [((0, 4.1, 0), 1.9), ((1.1, 3.5, .8), 1.3), ((-1.1, 3.7, -.6), 1.4)], 260, 1.35, '4d9c24', 'b2e04a', 8, .24, .3, 3)
    tree('TreeC', 6.0, [((-2.8, 6.2, 1.0), 2.1), ((2.7, 6.4, .4), 2.2), ((.4, 6.6, -2.7), 2.1), ((-.3, 7.0, 2.5), 2.0), ((0, 8.3, 0), 2.4), ((-2.0, 7.4, -1.6), 1.9)], 640, 1.7, '2f8020', '86c934', 12, .62, .8, 6)
    tree('TreePink', 3.6, [((0, 4.3, 0), 1.8), ((1.3, 3.8, .6), 1.4), ((-1.2, 3.9, -.5), 1.4)], 280, 1.3, 'c94b86', 'f7a8c8', 21, .22, .4, 3)
    for nm, bl, n, c1, c2, s in (('BushA', [((0, .55, 0), .85), ((.6, .42, .3), .6), ((-.55, .45, -.2), .62)], 110, '2f7d20', '7cc433', 4), ('BushB', [((0, .4, 0), .6), ((.35, .3, .1), .42)], 60, '3a8a24', '9ad43c', 9)):
        m = Model(nm, 'Nature', ao=0, angle=80)
        m.cards(bl, n, .8 if nm == 'BushA' else .62, c1, c2, seed=s)
    # hanging ivy for cliff faces
    m = Model('Ivy', 'Nature', ao=0, angle=80)
    rg = random.Random(5)
    bl = [((rg.uniform(-1.4, 1.4), -i * .42, rg.uniform(-.1, .15)), .62 - i * .03) for i in range(10)]
    m.cards(bl, 150, .85, '2d7a1e', '84c832', seed=6)

    GR = '8c8d93'
    for i, (sx, sy, sz) in enumerate(((1.8, 1.2, 1.5), (2.6, 1.6, 2.0), (1.1, .8, 1.0))):
        m = Model(f'Rock{i}', 'Nature', aodist=.6)
        m.rock((sx, sy, sz), 'a8a39a', (0, sy * .28, 0), seed=i + 1, bevel=.035)
    # Cliff modules, ~8 m wide, faces +Z, origin at ground centre.
    for i in range(4):
        m = Model(f'Cliff{i}', 'Nature', aodist=3)
        rg = random.Random(i * 17 + 5)
        H = (11, 9, 13, 10)[i]
        x = -4.2
        k = 0
        while x < 3.8:
            w = rg.uniform(2.4, 3.8)
            h = H * rg.uniform(.72, 1.05)
            m.rock((w * 1.25, h, rg.uniform(3.6, 5)), mixc(hexc(GR), hexc('6f7078'), rg.random() * .5), (x + w / 2, h * .42, rg.uniform(-.5, .5)), (rg.uniform(-4, 4), rg.uniform(-14, 14), rg.uniform(-4, 4)), cuts=20, seed=i * 10 + k, boxy=.8, bevel=.09, keep=.84)
            x += w * .82
            k += 1
        for j in range(3):
            s = rg.uniform(1.6, 3)
            m.rock((s * 1.3, s, s), GR, (rg.uniform(-3.4, 3.4), s * .25, rg.uniform(1.9, 2.8)), (0, rg.uniform(0, 360), 0), seed=i * 10 + 50 + j, bevel=.06, cuts=14)
    # Free-standing mesa column
    m = Model('Mesa', 'Nature', aodist=3)
    for j in range(5):
        a = j * 1.257
        m.rock((5.2, 14 - j, 5.2), mixc(hexc(GR), hexc('73747c'), j / 6), (math.cos(a) * 2.2, 5.2, math.sin(a) * 2.2), (0, j * 50, 0), cuts=20, seed=80 + j, boxy=.8, bevel=.1, keep=.84)
    m.rock((8, 2.4, 8), 'a8a39a', (0, .5, 0), seed=99, bevel=.08)
    # Flat stepping slabs for the parkour up the bluffs
    m = Model('Slab', 'Nature', aodist=1)
    m.rock((3.4, 1.2, 3.0), 'a8a39a', (0, -.55, 0), cuts=12, seed=120, boxy=.75, bevel=.05)

    # Grass and flowers (instanced; alpha = wind weight)
    def blades(name, n, h, w, c1, c2, seed, spread=.16, heads=None, lean=.5):
        m = Model(name, 'Nature', ao=0, angle=80)
        m.alphafn = lambda c: max(0, min(1, c.y / h))
        rg = random.Random(seed)
        for i in range(n):
            a, d = rg.uniform(0, 6.283), spread * math.sqrt(rg.random())
            bx, bz = math.cos(a) * d, math.sin(a) * d
            f = rg.uniform(0, 6.283)
            dx, dz = math.cos(f), math.sin(f)
            L = h * rg.uniform(.6, 1.05)
            ln = L * lean * rg.uniform(.3, 1)
            q = rg.uniform(0, 6.283)
            wx, wz = math.cos(q) * w, math.sin(q) * w
            vs = [(bx - wx, 0, bz - wz), (bx + wx, 0, bz + wz), (bx + dx * ln * .35 + wx * .7, L * .55, bz + dz * ln * .35 + wz * .7), (bx + dx * ln * .35 - wx * .7, L * .55, bz + dz * ln * .35 - wz * .7), (bx + dx * ln, L, bz + dz * ln)]
            m.poly(vs, [(0, 1, 2, 3), (3, 2, 4)], c1, 'Plant', recalc=False, vary=.08, colorfn=lambda c, b: mixc(col(c1), col(c2), max(0, min(1, c.y / h))))
            if heads and i % 2 == 0:
                tip = Vector((bx + dx * ln, L, bz + dz * ln))
                if heads[0] == 'flower':
                    P = 5
                    R_ = heads[2]
                    c = heads[1][i // 2 % len(heads[1])]
                    vv = [tip + Vector((0, .012, 0))]
                    for k in range(P * 2):
                        g = k / (P * 2) * 6.283
                        rr = R_ if k % 2 == 0 else R_ * .45
                        vv.append(tip + Vector((math.cos(g) * rr, .02 if k % 2 == 0 else 0, math.sin(g) * rr)))
                    m.poly(vv, [(0, 1 + (k + 1) % (P * 2), 1 + k) for k in range(P * 2)], c, 'Plant', recalc=False, vary=.05, colorfn=lambda cc, b, tip=tip, c=c: hexc('f7c531') if (cc - tip).length < .015 else hexc(c))
                else:
                    m.tube([tip - Vector((dx * .05, .12, dz * .05)), tip, tip + Vector((dx * .05, .06, dz * .05))], [.008, .02, .003], heads[1], 'Plant', 4, vary=.1)
        return m
    blades('Grass', 12, .34, .024, '5fae22', 'b6e04a', 1, .2)
    blades('GrassTall', 12, .85, .02, '7fb526', 'd8e45a', 2, .16)
    blades('Wheat', 8, 1.15, .012, 'a9b32a', 'f0cf45', 3, .14, ('wheat', 'f2c93a'), .35)
    blades('FlowerWhite', 12, .3, .008, '5fae22', '8fcf3a', 4, .24, ('flower', ['ffffff', 'fff6e0'], .055))
    blades('FlowerPink', 12, .28, .008, '5fae22', '8fcf3a', 5, .24, ('flower', ['f06ab0', 'ff9ad0', 'd85ae0'], .05))
    blades('FlowerBlue', 12, .32, .008, '5fae22', '8fcf3a', 6, .22, ('flower', ['7a6af0', '9a8aff', '5a7af0'], .045))
    m = Model('Mushroom', 'Nature', aodist=.2)
    for x, z, s in ((0, 0, 1), (.16, .08, .65), (-.1, .13, .5)):
        m.tube([(x, 0, z), (x, .16 * s, z)], [.035 * s, .028 * s], 'f0e6d0', 'Paint', 8)
        m.lathe([(0, .0), (.11 * s, .0), (.1 * s, .04 * s), (.05 * s, .085 * s), (0, .095 * s)], 'd9352a', 'Paint', (x, .14 * s, z), seg=12)
        for k in range(5): m.ball(.013 * s, 'ffffff', 'Paint', (x + math.cos(k * 1.3) * .065 * s, .14 * s + .063 * s, z + math.sin(k * 1.3) * .065 * s), sub=1)
    m = Model('Log', 'Nature', aodist=.4)
    ends = lambda c, b: hexc('8a5f3a') if (math.hypot(c.y - .28, c.z) * 22) % 1 < .35 else hexc('dcb680')
    m.tube([(-1.4, .28, 0), (-.5, .30, .03), (.5, .29, .05), (1.4, .27, 0)], [.31, .28, .27, .25], BARK, 'Bark', 18, curve=3, caps=False)
    for x, r_ in ((1.40, .25), (-1.40, .31)): m.lathe([(r_, -.02), (r_, .01), (r_ * .93, .022), (0, .022)], 'dcb680', 'Wood', (x, .28, 0), (0, 0, -90 if x > 0 else 90), colorfn=ends)
    m.tube([(.4, .5, 0), (.46, .70, .05), (.5, .88, .12)], [.08, .06, .045], BARK, 'Bark', 12, curve=3)
    for x, z, k in ((-.6, .24, 1), (-.45, .28, .7), (-.75, .27, .6)): m.lathe([(0, .0), (.09 * k, .0), (.08 * k, .03 * k), (.04 * k, .06 * k), (0, .066 * k)], 'e8843a', 'Paint', (x, .50 - abs(z) * .2, z), (50, 0, 0), curve=2)
    m = Model('Stump', 'Nature', aodist=.4)
    m.lathe([(.62, -.1), (.52, .05), (.42, .22), (.40, .52), (.41, .56), (.37, .575), (0, .575)], BARK, 'Bark', colorfn=lambda c, b: (hexc('8a5f3a') if (math.hypot(c.x, c.z) * 20) % 1 < .35 else hexc('dcb680')) if c.y > .57 else b)
    for i in range(5): a = i * 1.257 + .3; m.tube([(math.cos(a) * .30, .24, math.sin(a) * .30), (math.cos(a) * .60, .07, math.sin(a) * .60), (math.cos(a) * .98, -.08, math.sin(a) * .98)], [.15, .12, .03], BARK, 'Bark', 10, curve=3)
    # clipped hedge, 3 m long
    m = Model('Hedge', 'Nature', ao=0, angle=80)
    rg = random.Random(31); bl = []
    for i in range(8): bl += [((-1.4 + i * .4, .34, rg.uniform(-.06, .06)), .46), ((-1.4 + i * .4, .72, rg.uniform(-.06, .06)), .42)]
    m.cards(bl, 210, .62, '2c7420', '7cbf34', seed=33)
    # cave dressing
    for i in range(2):
        m = Model(f'Crystal{i}', 'Nature', aodist=.5); rg = random.Random(40 + i); c0, c1 = (('5a2fd0', 'd9b8ff'), ('c02a86', 'ffb8e0'))[i]
        for k in range(8):
            a = k * 2.4; h = (1.9, 1.3, 1.0, .9, .7, .6, .5, .42)[k]; q = .13 + h * .085; t = 0 if k == 0 else rg.uniform(14, 40)
            m.lathe([(q * .72, -.2), (q, h * .12), (q * .92, h * .72), (0, h)], c0, 'Glaze', (math.cos(a) * .26 * min(k, 2), 0, math.sin(a) * .26 * min(k, 2)), (math.sin(a) * t, 0, -math.cos(a) * t), seg=6, smooth=False, colorfn=lambda c, b, h=h, c0=c0, c1=c1: mixc(hexc(c0), hexc(c1), max(0, min(1, c.y / h))))
        m.rock((1.5, .5, 1.3), '6a5f78', (0, .02, 0), seed=200 + i, bevel=.03)
    for i in range(2):
        m = Model(f'Stalagmite{i}', 'Nature', aodist=1); rg = random.Random(50 + i)
        for k in range(4):
            a = k * 1.9; h = (4.2, 2.4, 1.6, 1.0)[k] * (1, .7)[i]; q = h * .17 + .16; n = [rg.uniform(.86, 1.12) for _ in range(6)]
            m.lathe([(q * 1.35, -.3), (q * n[0], h * .12), (q * .80 * n[1], h * .3), (q * .62 * n[2], h * .48), (q * .45 * n[3], h * .66), (q * .26 * n[4], h * .84), (q * .10, h * .97), (0, h)], mixc(hexc('7d6f8c'), hexc('5a4e6a'), rg.random()), 'Rock', (math.cos(a) * .75 * min(k, 1), 0, math.sin(a) * .75 * min(k, 1)), (rg.uniform(-5, 5), 0, rg.uniform(-5, 5)), curve=2)
    m = Model('RootArch', 'Nature', aodist=1.2); rg = random.Random(60)      # beet roots that broke through the cave roof
    for k in range(5):
        a = rg.uniform(-.35, .35); R = 3.2 + rg.uniform(-.4, .4); o = (k - 2) * .30; w = .34 - abs(k - 2) * .07
        pts = [(math.cos(t) * R, math.sin(t) * (4.4 + rg.uniform(-.3, .3)) - .4, o + math.sin(t * 2 + k) * .35 + a) for t in [math.pi * q / 9 for q in range(10)]]
        m.tube(pts, [w * 1.35] + [w * rg.uniform(.82, 1.1) for _ in range(8)] + [w * 1.35], mixc(hexc('7a2447'), hexc('5d3a2c'), rg.random()), 'Bark', 14, curve=3)
    for k in range(9): t = rg.uniform(.5, 2.6); p = Vector((math.cos(t) * 3.2, math.sin(t) * 4.4 - .5, rg.uniform(-.5, .5))); m.tube([p, p + Vector((rg.uniform(-.2, .2), -.5, rg.uniform(-.2, .2))), p + Vector((rg.uniform(-.3, .3), rg.uniform(-1.3, -.8), rg.uniform(-.3, .3)))], [.045, .028, .006], '7a2447', 'Bark', 8, curve=3)
    m = Model('GlowShroom', 'Nature', aodist=.3)
    for x, z, k in ((0, 0, 1), (.30, .12, .62), (-.22, .20, .48), (.06, -.26, .36)):
        m.tube([(x, -.05, z), (x + .02, .24 * k, z), (x, .50 * k, z)], [.075 * k, .050 * k, .045 * k], 'cfe6ff', 'Paint', 12, curve=3)
        m.lathe([(0, .05 * k), (.12 * k, .03 * k), (.27 * k, -.04 * k), (.29 * k, -.01 * k), (.23 * k, .10 * k), (.11 * k, .18 * k), (0, .205 * k)], '48e0c8', 'Emit', (x, .48 * k, z), curve=2, vary=0)


if __name__ == '__main__':
    reset(); build()
    finish_all(os.path.join(ROOT, 'blender', 'nature.blend'), sys.argv[-1] if sys.argv[-1].endswith('.png') else None)
