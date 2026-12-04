"""Farm structures and everything you can interact with."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *
import beets

WOOD, WOODL, WOODD, STEEL, STEELD = 'a8703c', 'c99a5f', '6b4527', 'a9b0ba', '4b515b'
BEET, TEAL, CREAM, BRASS, DARK = 'a3205a', '22a79b', 'efe0c0', 'd9a441', '2b2d35'
RED, WHITE, STONE, STONEL, HAY = 'b5342c', 'efe6d2', '9c978c', 'c4beb0', 'dcb868'


def planks_wall(p, w, h, th, color, at, rot=(0, 0, 0), pw=.42, holes=(), seed=0, gable=None, bev=.018):
    """Vertical-plank wall, centred in x, base at y=0, facing +Z, with rectangular holes."""
    r = random.Random(seed)
    n = max(1, round(w / pw))
    pw = w / n
    M = Matrix.Translation(Vector(at)) @ Euler([math.radians(a) for a in rot], 'YXZ').to_matrix().to_4x4()
    for i in range(n):
        x = -w / 2 + (i + .5) * pw
        top = gable(x) if gable else h
        segs = [(0, top)]
        for hx, hy, hw, hh in holes:
            if abs(x - hx) < hw / 2:
                ns = []
                for a, b in segs:
                    if hy > a: ns.append((a, min(b, hy)))
                    if hy + hh < b: ns.append((max(a, hy + hh), b))
                segs = [s for s in ns if s[1] - s[0] > .05]
        for a, b in segs:
            p.box((pw * .985, b - a, th * r.uniform(.8, 1.1)), color, 'Wood', matrix=M @ Matrix.Translation((x, (a + b) / 2, r.uniform(-.012, .012))), bevel=bev, vary=.12, grain=1)


def crate(m, at=(0, 0, 0), full=True):
    x, y, z = at
    W, H, D = .8, .44, .58
    for s in (-1, 1):
        for k in range(3):
            m.plank((W, .12, .028), WOODL, (x, y + .07 + k * .145, z + s * D / 2))
            m.plank((.028, .12, D), WOODL, (x + s * W / 2, y + .07 + k * .145, z))
        for t in (-1, 1): m.plank((.06, H, .06), WOOD, (x + s * (W / 2 - .04), y + H / 2, z + t * (D / 2 - .04)))
    m.plank((W, .03, D), WOOD, (x, y + .015, z))
    m.prism([(-.05, -.05), (.05, -.05), (.05, .05), (-.05, .05)], .01, BEET, 'Paint', (x, y + .215, z + D / 2 + .016), (0, 0, 45))
    if full:
        r = random.Random(3)
        for ix in range(5):
            for iz in range(4):
                beets.bulb(m, 8, [(0, .09), (.1, .078), (.142, 0), (.1, -.12), (.02, -.24), (0, -.3)], pos=(x - .28 + ix * .14 + r.uniform(-.02, .02), y + .4 + r.uniform(-.03, .04), z - .18 + iz * .12), rot=(r.uniform(50, 120), r.uniform(0, 360), 0), scale=(.72,) * 3, mat='Paint')
        for i in range(7): beets.leaf(m, r.uniform(0, 6.28), .9, .3, .13, 4, .6, (x + r.uniform(-.2, .2), y + .46, z + r.uniform(-.12, .12)), i, 'Leafy')


def build():
    # --- selling ---------------------------------------------------------
    m = Model('SellChute', 'Props', aodist=1)
    for i in range(12):
        a = i / 12 * 360
        m.box((.50, .2, .5), STONE, 'Rock', (math.sin(math.radians(a)) * .98, .09, math.cos(math.radians(a)) * .98), (0, a, 0), bevel=.03, taper=.94, vary=.12)
    m.cyl(.85, .2, STONEL, 'Rock', (0, .08, 0), seg=24)
    m.lathe([(.60, .1), (.56, .25), (.52, .6), (.56, .9), (.70, 1.1), (.86, 1.2), (.90, 1.26), (.86, 1.32), (.76, 1.3), (.60, 1.12), (.46, .85), (.42, .3), (0, .3)], TEAL, 'Glaze', seg=28, vary=0, colorfn=lambda c, b: mixc(hexc('0d1b20'), b, max(0, min(1, (c.y - .5) * 1.7))) if math.hypot(c.x, c.z) < .62 and c.y > .29 and math.hypot(c.x, c.z) < .44 + max(0, c.y - .8) * .55 else b)
    for y, rr in ((.26, .585), (.94, .605)): m.torus(rr, .042, BRASS, 'Metal', (0, y, 0), seg=28)
    for i in range(10):
        a = i / 10 * 6.283; m.ball(.03, 'f5cf7a', 'Metal', (math.cos(a) * .63, .26, math.sin(a) * .63), sub=1)
    m.prism([(0, .16), (.13, .0), (.05, .0), (.05, -.13), (-.05, -.13), (-.05, .0), (-.13, .0)][::-1], .05, 'f5e6c4', 'Paint', (0, .60, .53), (0, 0, 180), bevel=.01)

    m = Model('SellChuteLocked', 'Props', aodist=1)
    for i in range(12):
        a = i / 12 * 360
        m.box((.50, .2, .5), STONE, 'Rock', (math.sin(math.radians(a)) * .98, .09, math.cos(math.radians(a)) * .98), (0, a, 0), bevel=.03, taper=.94, vary=.12)
    for i in range(5): m.plank((1.7 - abs(i - 2) * .22, .06, .31), WOODL, (0, .22, -.66 + i * .33))
    m.plank((1.5, .06, .18), WOOD, (0, .28, 0), (0, 40, 0)); m.plank((1.5, .06, .18), WOOD, (0, .33, 0), (0, -40, 0))

    m = Model('Crate', 'Props', aodist=.4); crate(m)

    # --- barriers ---------------------------------------------------------
    m = Model('StoneWall', 'Props', aodist=.4)
    r = random.Random(4)
    for row in range(3):
        x = -1.35 + (row % 2) * .2
        while x < 1.2:
            w = r.uniform(.4, .75)
            m.rock((w * 1.08, .38, .62 - row * .06), mixc(hexc(STONE), hexc(STONEL), r.random()), (x + w / 2, .13 + row * .31, r.uniform(-.03, .03)), (0, r.uniform(-5, 5), 0), cuts=9, seed=int(x * 100) + row * 7, boxy=.85, sub=2, bevel=0, dissolve=16, keep=.86)
            x += w

    # --- rewards and interactables ------------------------------------------
    m = Model('CoinPile', 'Props', aodist=.2)
    r = random.Random(2)
    for i in range(26):
        a, d = r.uniform(0, 6.28), .34 * math.sqrt(r.random()); m.cyl(.1, .03, 'f5c22f', 'Metal', (math.cos(a) * d, .02 + (.34 - d) * .42 * r.random(), math.sin(a) * d), (r.uniform(-28, 28), 0, r.uniform(-28, 28)), seg=14, bevel=.006)

    # --- signage --------------------------------------------------------------
    def sign(name, txt, sz=.2, w=1.9):
        m = Model('Sign_' + name, 'Signs', aodist=.15); m.plank((w, .2, .05), WOODL, (0, .1, 0)); m.plank((w * .97, .2, .05), WOODL, (0, -.1, .004)); m.text(txt, sz, '2a1a12', (0, .0, .032), (0, 180, 0), .014)
        for s in (-1, 1): m.ball(.018, STEELD, 'Metal', (s * w * .44, .1, .03), sub=1)
    for n, t in (('Pitchfork', 'PITCHFORK'), ('Rake', 'RAKE'), ('Vacuum', 'BEET VACUUM'), ('Launcher', 'BEET LAUNCHER'), ('Beacon', 'ROBO-BEACON'), ('Collection', 'FIGURINES'), ('Replant', 'RESCUE LOST BEETS')): sign(n, t, .2 if len(t) < 14 else .17)
    for n, t in (('Meadow', 'MEADOW'), ('Maze', 'HAY MAZE'), ('Terraces', 'TERRACES'), ('Bluffs', 'SEA BLUFFS'), ('Barn', 'BARN')):
        m = Model('Post_' + n, 'Signs', aodist=.3); m.plank((.14, 2.0, .14), WOOD, (0, 1.0, 0), bevel=.02); m.prism([(-.75, -.17), (.6, -.17), (.82, 0), (.6, .17), (-.75, .17)], .06, WOODL, 'Wood', (0, 1.68, .09), bevel=.012)
        m.text(t, .24, '2a1a12', (-.02, 1.67, .13), (0, 180, 0), .014); m.text(t, .24, '2a1a12', (-.02, 1.67, .05), (0, 0, 0), .014)
    for pr in (90, 240, 900, 1600, 600):
        m = Model(f'Price_{pr}', 'Signs', aodist=.15); m.box((.62, .42, .05), '8a8278', 'Wood', (0, 0, 0), bevel=.015); m.box((.56, .16, .02), 'd8342c', 'Paint', (0, .09, .03), bevel=.004)
        m.text('FOR SALE', .12, 'ffffff', (0, .088, .044), (0, 180, 0), .008); m.text(str(pr), .18, 'fff4d8', (-.05, -.095, .03), (0, 180, 0), .012); m.cyl(.06, .02, 'f5c22f', 'Metal', (.2, -.09, .03), (90, 0, 0), seg=14)
        for s in (-1, 1): m.tube([(s * .2, .2, 0), (0, .42, 0)], .008, '8a6a3a', 'Cloth', 5)

    # --- set dressing ------------------------------------------------------------
    m = Model('Cart', 'Props', aodist=.6)
    for i in range(5): m.plank((2.6, .07, .25), WOODL, (0, .75, -.5 + i * .25))
    for s in (-1, 1):
        for k in range(2): m.plank((2.6, .24, .06), WOOD, (0, .92 + k * .26, s * .68), (s * -10, 0, 0))
        for k in range(12): a = k / 12 * 6.283; m.beam((0, .55, s * .85), (math.cos(a) * .5, .55 + math.sin(a) * .5, s * .85), .025, WOODL, 'Wood')
        m.torus(.52, .055, WOODD, 'Wood', (0, .55, s * .85), (90, 0, 0), seg=24, rs=6); m.cyl(.1, .16, STEELD, 'Metal', (0, .55, s * .85), (90, 0, 0)); m.beam((1.2, .72, s * .4), (2.7, .35, s * .4), .045, WOOD, 'Wood')
    m.plank((.06, .5, 1.3), WOOD, (-1.28, 1.02, 0))
    m = Model('Windmill', 'Props', aodist=2)
    m.lathe([(2.5, 0), (2.3, 2.6), (1.75, 8.2), (0, 8.2)], WHITE, 'Paint', seg=8, smooth=False); m.lathe([(2.75, 0), (2.6, .9), (2.45, .95)], STONE, 'Rock', seg=8, smooth=False); m.lathe([(2.05, 0), (1.9, .2), (.9, 1.7), (0, 2.2)], RED, 'Wood', (0, 8.2, 0), seg=8, smooth=False)
    m.box((1.1, 2.0, .14), WOODD, 'Wood', (0, 1.0, 2.36), (-4, 0, 0)); m.box((.8, .8, .12), '6fb4d8', 'Paint', (0, 5.2, 1.98), (-5.5, 0, 0)); m.beam((0, 8.3, 1.2), (0, 8.5, 2.6), .18, WOODD, 'Wood')
    b = m.part('Blades', (0, 8.5, 2.6)); b.ball(.3, BRASS, 'Metal', (0, 8.5, 2.65))
    for k in range(4):
        a = k * math.pi / 2; dx, dy = math.cos(a), math.sin(a); b.beam((0, 8.5, 2.6), (dx * 5.2, 8.5 + dy * 5.2, 2.6), .07, WOOD, square=True)
        for j in range(9):
            t = 1.2 + j * .46; b.box((1.15 if abs(dy) > .5 else .07, .07 if abs(dy) > .5 else 1.15, .05), WOODL, 'Wood', (dx * t - dy * .6, 8.5 + dy * t + dx * .6, 2.6), bevel=0)
        b.poly([(dx * 1.2 - dy * u, 8.5 + dy * 1.2 + dx * u, 2.57) if q == 0 else (dx * 5 - dy * u, 8.5 + dy * 5 + dx * u, 2.57) for q, u in ((0, .08), (0, 1.15), (1, 1.15), (1, .08))], [(0, 1, 2, 3)], CREAM, 'Leafy')

    # --- the great gate -------------------------------------------------------------
    m = Model('GreatGate', 'Props', aodist=3)
    for s in (-1, 1):
        m.box((3.2, 11, 3.4), STONE, 'Rock', (s * 5.6, 5.5, 0), bevel=.14); m.box((3.8, 1.0, 4.0), STONEL, 'Rock', (s * 5.6, .5, 0), bevel=.12); m.box((3.8, .9, 4.0), STONEL, 'Rock', (s * 5.6, 11.2, 0), bevel=.12); m.box((2.0, 6, .1), BEET, 'Cloth', (s * 5.6, 6.6, 1.78), bevel=.02)
        beets.bulb(m, 16, pos=(s * 5.6, 7.0, 1.86), scale=(4.2, 4, .7), fn=lambda c, b: hexc('f2c95a'), mat='Metal'); beets.bulb(m, 22, pos=(s * 5.6, 13.6, 0), scale=(11, 11, 11), mat='Glaze'); beets.greens(m, 9, 0, 4, 1.8, 5, (s * 5.6, 14.5, 0), 3, 'Leafy')
    for i in range(13):
        a = (i + .5) / 13 * math.pi; m.box((1.75, 1.6, 3.2), mixc(hexc(STONE), hexc(STONEL), (i % 2) * .8), 'Rock', (math.cos(a) * 4.6, 8.0 + math.sin(a) * 4.4, 0), (0, 0, math.degrees(a) - 90), bevel=.09)
    for i in range(5): a = (i + 1) / 6 * math.pi; m.ball(.28, '8ad8ff', 'Emit', (math.cos(a) * 4.6, 8 + math.sin(a) * 4.4, 1.65), sub=2)
    for s, nm in ((-1, 'DoorL'), (1, 'DoorR')):
        d = m.part(nm, (s * 4.0, 0, 0))
        d.prism([(0, 0), (s * 4.0, 0), (s * 4.0, 8)] + [(s * 4.0 * math.cos(t), 8 + 3.7 * math.sin(t)) for t in (.4, .8, 1.2)] + [(0, 11.7)], .6, '7f7a88', 'Rock', bevel=.05)
        for y in (2.2, 5, 7.8): d.box((3.7, .3, .75), BRASS, 'Metal', (s * 2.0, y, 0), bevel=.04)
        d.torus(1.5, .16, 'f2c95a', 'Metal', (0, 5.0, .36), (90, 0, 0) if s > 0 else (90, 0, 0), seg=16, rs=8, arc=.5, scale=(1, 1, 1)) if False else None
        d.ball(.28, BRASS, 'Metal', (s * .5, 3.7, .42))
    m = Model('Stairs', 'Props', aodist=1)
    for i in range(10): m.box((9, .42, 1.2), STONEL, 'Rock', (0, -.2 + i * .3, -i * .9), bevel=.05, vary=.06)
    for s in (-1, 1):
        m.box((.8, 1.2, 10), STONE, 'Rock', (s * 4.9, 1.7, -4.1), (18.4, 0, 0), bevel=.08)
        for z, y in ((.5, .6), (-8.8, 3.6)): m.box((1.2, 2.2, 1.2), STONEL, 'Rock', (s * 4.9, y, z), bevel=.08)
    m = Model('JuiceTable', 'Props', aodist=.6)
    m.lathe([(0, 0), (.62, 0), (.66, .03), (.66, .10), (.60, .15), (.40, .17), (.30, .26), (.25, .45), (.27, .60), (.40, .70), (.74, .74), (.80, .78), (.80, .86), (.76, .90), (0, .90)], STONEL, 'Rock', curve=2)
    m.lathe([(.60, .0), (.62, .012), (.50, .012), (.48, 0)], BRASS, 'Metal', (0, .90, 0))
    for k in range(6): m.box((.05, .34, .05), BRASS, 'Metal', (math.sin(k * 1.047) * .275, .43, math.cos(k * 1.047) * .275), (0, k * 60, 0), bevel=.012)
    rewards(); gates(); ritual(); machines(); dressing()
    # --- barn -----------------------------------------------------------------------
    barn()


def key(m, at=(0, 0, 0), k=1.0):
    """Big old iron key with a beet in its ring. Stands on its teeth, 1 m tall."""
    x, y, z = at
    P = lambda a, b, c=0: (x + a * k, y + b * k, z + c * k)
    G = 'e8b040'
    m.tube([P(0, .06), P(0, .60)], [.026 * k, .030 * k], '4a4d5a', 'Metal', 16)
    for b in (.10, .20, .52, .58): m.torus(.034 * k, .009 * k, G, 'Metal', P(0, b), seg=28, rs=8)
    m.ball(.032 * k, G, 'Metal', P(0, .05))
    for b, l in ((.095, .15), (.185, .105)):
        m.box((l * k, .052 * k, .030 * k), '4a4d5a', 'Metal', P(l / 2 + .015, b + .02), bevel=.007 * k, seg=2); m.box((.030 * k, .075 * k, .034 * k), '4a4d5a', 'Metal', P(l + .006, b + .012), bevel=.007 * k, seg=2)
    m.torus(.158 * k, .030 * k, G, 'Metal', P(0, .775), (90, 0, 0), seg=44, rs=14)
    for a in range(4): t = a * math.pi / 2 + math.pi / 4; m.ball(.034 * k, G, 'Metal', P(math.cos(t) * .158, .775 + math.sin(t) * .158))
    beets.bulb(m, 28, pos=P(0, .785), scale=(.82 * k, .72 * k, .60 * k), mat='Glaze'); beets.greens(m, 5, 0, .22 * k, .11 * k, 7, P(0, .845), 4, 'Leafy', .7)


def rewards():
    # Carved plinth. The two medallions light up when the prize is ready.
    m = Model('Pedestal', 'Props', aodist=.6)
    m.lathe([(0, 0), (.74, 0), (.76, .02), (.76, .10), (.73, .13), (.60, .13), (.60, .22), (.57, .25), (0, .25)], STONE, 'Rock')
    for i in range(14): a = i / 14 * 360; m.box((.30, .13, .22), mixc(hexc(STONE), hexc(STONEL), (i * 7 % 5) / 5), 'Rock', (math.sin(math.radians(a)) * .68, .065, math.cos(math.radians(a)) * .68), (0, a, 0), bevel=.024, seg=2)
    m.box((.70, .66, .70), STONEL, 'Rock', (0, .56, 0), bevel=.05, seg=3, taper=.88)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box((.13, .68, .13), STONE, 'Rock', (sx * .315, .56, sz * .315), (sz * 3.2, 0, -sx * 3.2), bevel=.025, seg=2)
    m.box((.80, .10, .80), STONE, 'Rock', (0, .90, 0), bevel=.03, seg=2); m.box((.72, .07, .72), STONEL, 'Rock', (0, .975, 0), bevel=.025, seg=2)
    m.lathe([(.27, 0), (.27, .012), (.22, .012), (.21, .004), (0, .004)], STONE, 'Rock', (0, 1.008, 0))
    for q in range(4): m.lathe([(.19, 0), (.20, .010), (.185, .024), (.165, .020), (.155, .006), (0, .006)], STONE, 'Rock', (math.sin(q * math.pi / 2) * .338, .56, math.cos(q * math.pi / 2) * .338), (93 if q % 2 == 0 and q < 2 else 90, 90 * q, 0))
    for nm, kind in (('IconKey', 0), ('IconProp', 1)):
        g = m.part(nm, (0, .56, 0))
        for q in range(4):
            M = Matrix.Rotation(q * math.pi / 2, 4, 'Y') @ Matrix.Translation((0, .56, .352))
            def at(x, y): return M @ Vector((x, y, 0))
            if kind == 0:
                g.tube([at(math.cos(t) * .045, .055 + math.sin(t) * .045) for t in [i / 16 * math.tau for i in range(16)]], .010, 'f2b93a', 'Emit', 8, closed=True, vary=0); g.tube([at(0, .01), at(0, -.105)], .010, 'f2b93a', 'Emit', 8, vary=0)
                for y in (-.095, -.065): g.tube([at(0, y), at(.042, y)], .010, 'f2b93a', 'Emit', 8, vary=0)
            else:
                g.ball(.020, 'f2b93a', 'Emit', at(0, 0), vary=0)
                for k in range(3): t = k / 3 * math.tau + .5; g.tube([at(math.cos(t) * .02, math.sin(t) * .02), at(math.cos(t + .25) * .07, math.sin(t + .25) * .07), at(math.cos(t) * .115, math.sin(t) * .115)], [.008, .019, .006], 'f2b93a', 'Emit', 8, curve=3, vary=0)

    m = Model('Key', 'Props', aodist=.1); key(m)

    m = Model('Coin', 'Props', aodist=.05)
    m.lathe([(0, 0), (.112, 0), (.120, -.006), (.134, -.006), (.140, .002), (.140, .030), (.134, .038), (.120, .038), (.112, .032), (0, .032)], 'f5c22f', 'Metal', (0, 0, -.016), (90, 0, 0)); beets.bulb(m, 20, pos=(0, .012, 0), scale=(.46, .40, .16), fn=lambda c, b: hexc('ffe27a'), mat='Metal'); beets.greens(m, 3, 0, .05, .04, 4, (0, .05, 0), 2, 'Metal', .8, across=2)

    # Chest: iron-bound, with gold inside for when the lid goes up.
    m = Model('Chest', 'Props', aodist=.4)
    for i in range(4): m.plank((.92, .118, .58), WOOD, (0, .075 + i * .12, 0), bevel=.016, seg=2)
    m.box((.96, .05, .62), WOODD, 'Wood', (0, .025, 0), bevel=.014); m.box((.84, .02, .50), '3a2414', 'Wood', (0, .40, 0), bevel=0)
    for x in (-.40, .40): m.box((.085, .50, .615), 'd9a441', 'Metal', (x, .26, 0), bevel=.014, seg=2)
    for x in (-.40, .40):
        for y in (.08, .44):
            for z in (-.312, .312): m.ball(.014, 'f7dd8a', 'Metal', (x, y, z))
    for s in (-1, 1): m.torus(.062, .012, STEELD, 'Metal', (s * .472, .28, 0), (0, 90, 0) if False else (90, 90, 0), seg=24, rs=8, arc=.5)
    r = random.Random(3)
    for i in range(34): a, d = r.uniform(0, 6.283), math.sqrt(r.random()); m.cyl(.052, .014, 'f7c83a', 'Metal', (math.cos(a) * d * .34, .42 + (1 - d) * .075 + r.uniform(0, .012), math.sin(a) * d * .18), (r.uniform(-32, 32), 0, r.uniform(-32, 32)), seg=16, bevel=.003)
    for i, c in enumerate(('e0304a', '35b56a', '3a7ae0')): m.ball(.028, c, 'Glaze', (-.16 + i * .15, .505, .05 - i * .04), scale=(1, .8, 1))
    l = m.part('Lid', (0, .49, -.28))
    for i in range(8):
        a = (i + .5) / 8 * math.pi
        l.box((.92, .036, .122), WOODL, 'Wood', (0, .50 + math.sin(a) * .262, math.cos(a) * .272), (90 - math.degrees(a), 0, 0), bevel=.010, seg=2, vary=.08)
    for s in (-1, 1): l.prism([(math.cos(i / 12 * math.pi) * .262, math.sin(i / 12 * math.pi) * .252) for i in range(13)], .03, WOOD, 'Wood', (s * .43, .50, 0), (0, 90, 0))
    for x in (-.40, .40): l.tube([(x, .50 + math.sin(i / 14 * math.pi) * .288, math.cos(i / 14 * math.pi) * .300) for i in range(15)], .038, 'd9a441', 'Metal', 12, flat=.5)
    l.box((.96, .045, .04), 'd9a441', 'Metal', (0, .505, .285), bevel=.012)
    l.box((.15, .17, .045), 'f2c230', 'Metal', (0, .475, .315), bevel=.020, seg=3); l.cyl(.020, .012, DARK, 'Rubber', (0, .488, .341), (90, 0, 0)); l.box((.013, .045, .012), DARK, 'Rubber', (0, .462, .341), bevel=0)

    # Drinking fountain. The bowl is hollow and the water sits well inside it.
    m = Model('Fountain', 'Props', aodist=.7)
    m.lathe([(0, 0), (.78, 0), (.82, .03), (.82, .12), (.78, .16), (.62, .16), (.60, .24), (.56, .27), (0, .27)], STONE, 'Rock', (0, 0, .12))
    m.lathe([(.36, .26), (.30, .34), (.24, .50), (.24, .62), (.30, .74), (.46, .82), (.62, .90), (.70, 1.00), (.72, 1.08), (.69, 1.13), (.62, 1.13), (.585, 1.08), (.56, 1.00), (.48, .93), (.30, .885), (0, .87)], STONEL, 'Rock', (0, 0, .12), curve=2)
    for i in range(12): a = i / 12 * math.tau; m.box((.15, .075, .035), STONE, 'Rock', (math.sin(a) * .700, 1.035, .12 + math.cos(a) * .700), (-12, math.degrees(a), 0), bevel=.012, seg=2)
    m.box((1.12, 1.52, .26), STONE, 'Rock', (0, .76, -.72), bevel=.05, seg=3); m.cyl(.56, .26, STONE, 'Rock', (0, 1.52, -.72), (90, 0, 0), bevel=.04)
    m.torus(.50, .045, STONEL, 'Rock', (0, 1.52, -.585), (90, 0, 0), seg=44, rs=10); m.cyl(.43, .05, '747a86', 'Rock', (0, 1.52, -.60), (90, 0, 0))
    for s in (-1, 1): m.box((.16, 1.46, .34), STONEL, 'Rock', (s * .56, .73, -.70), bevel=.04, seg=2); m.ball(.10, STONEL, 'Rock', (s * .56, 1.54, -.70))
    beets.bulb(m, 28, pos=(0, 1.56, -.56), scale=(1.45, 1.35, .95), mat='Glaze'); beets.greens(m, 5, 0, .34, .16, 8, (0, 1.68, -.54), 6, 'Leafy', .9)
    m.tube([(0, 1.44, -.50), (0, 1.44, -.36), (0, 1.40, -.28), (0, 1.355, -.262)], [.036, .034, .034, .040], BRASS, 'Metal', 16, curve=3); m.torus(.041, .010, BRASS, 'Metal', (0, 1.352, -.262), seg=24, rs=8)
    w = m.part('Water', (0, 1.04, .12)); w.lathe([(0, 0), (.30, .002), (.572, 0)], '5fe0f5', 'Water2', (0, 1.04, .12), uvs=1)
    w = m.part('Stream', (0, 1.35, -.26)); w.tube([(0, 1.36, -.262), (0, 1.30, -.250), (0, 1.18, -.215), (0, 1.03, -.165)], [.026, .023, .021, .030], 'bdf6ff', 'Water2', 14, curve=4)

    m = Model('Juice', 'Props', aodist=.1); m.lathe([(0, 0), (.10, 0), (.16, .03), (.205, .10), (.20, .19), (.14, .27), (.075, .31), (.058, .35), (.058, .40), (.074, .41), (.074, .43), (.05, .43), (0, .42)], 'b8246a', 'Glaze', curve=3)
    m.lathe([(.048, 0), (.056, .03), (.050, .07), (0, .075)], WOODL, 'Wood', (0, .41, 0)); m.torus(.066, .011, 'c9a05a', 'Cloth', (0, .345, 0), seg=28, rs=8); beets.greens(m, 5, 0, .16, .08, 6, (0, .475, 0), 2, 'Leafy', .8)
    m.lathe([(.206, .0), (.209, .01), (.207, .09), (.200, .10)], CREAM, 'Cloth', (0, .10, 0)); beets.bulb(m, 16, pos=(0, .158, .203), scale=(.26, .24, .06), mat='Paint', exact=True)

    # Targets: a bullseye on a swivel, for posts, walls and ropes.
    def bull(m, part=None):
        q = part or m
        q.lathe([(0, -.05), (.46, -.05), (.52, -.035), (.54, 0), (.52, .032), (.47, .04), (0, .04)], WOOD, 'Wood', (0, 0, 0), (90, 0, 0))
        for i, (rr, c) in enumerate(((.49, RED), (.385, 'fbf3df'), (.28, RED), (.17, 'fbf3df'), (.085, 'f2b81e'))): q.lathe([(0, .0), (rr - .008, 0), (rr, -.006), (rr, -.03)], c, 'Paint', (0, 0, .046 + i * .007), (90, 0, 0), vary=0)
        for x, y in ring(8, .515): q.ball(.014, BRASS, 'Metal', (x, y, .012))
    def ring(n, R): return [(math.cos(i / n * math.tau) * R, math.sin(i / n * math.tau) * R) for i in range(n)]
    m = Model('TargetPost', 'Props', aodist=.3)      # stands on the ground, bullseye 2.6 m up
    m.tube([(0, -.2, -.10), (0, 1.2, -.11), (0, 2.75, -.10)], [.085, .075, .07], WOODD, 'Wood', 14); m.lathe([(.09, 0), (.10, .03), (.02, .12), (0, .125)], BEET, 'Paint', (0, 2.74, -.10))
    for s in (-1, 1): m.beam((s * .42, -.05, -.10), (0, .75, -.10), .04, WOOD, 'Wood')
    for k in range(3): m.ball(.20 - k * .03, STONE, 'Rock', ((k - 1) * .18, .03, -.02 - .12 * (k % 2)), scale=(1, .6, 1))
    b = m.part('Bull', (0, 2.15, 0)); bull(m, b)
    for v in b.bm.verts: v.co.y += 2.15
    m = Model('TargetWall', 'Props', aodist=.3)      # bolted flat to a cliff, barn or hay wall
    m.box((.16, .16, .30), STEELD, 'Metal', (0, 0, -.20), bevel=.02); m.lathe([(0, 0), (.14, 0), (.15, .03), (0, .05)], STEELD, 'Metal', (0, 0, -.36), (90, 0, 0)); b = m.part('Bull', (0, 0, 0)); bull(m, b)
    m = Model('TargetBalloon', 'Props', aodist=.5)      # hangs below a beet balloon
    b = m.part('Bull', (0, 0, 0)); bull(m, b)
    f = m.part('Balloon', (0, .55, 0))
    for s in (-1, 1): f.tube([(s * .30, .44, 0), (s * .16, 1.2, 0), (s * .05, 1.75, 0)], .010, 'c9a05a', 'Cloth', 8, curve=3)
    f.lathe([(0, 1.66), (.05, 1.68), (.10, 1.80), (.36, 2.15), (.68, 2.62), (.80, 3.05), (.72, 3.45), (.44, 3.74), (.16, 3.82), (0, 3.80)], BEET, 'Glaze', curve=3, colorfn=lambda c, b: mixc(b, hexc('e86aa0'), .55 if int((math.atan2(c.z, c.x) / math.tau * 12) % 2) else 0)); beets.greens(f, 7, 0, .95, .45, 8, (0, 3.74, 0), 5, 'Leafy', 1.0)

    m = Model('Lever', 'Props', aodist=.2)
    m.box((.62, .74, .09), STEELD, 'Metal', (0, 0, 0), bevel=.035, seg=3); m.box((.50, .62, .03), '6a717d', 'Metal', (0, 0, .045), bevel=.012)
    for x in (-.25, .25):
        for y in (-.31, .31): m.ball(.022, BRASS, 'Metal', (x, y, .048))
    m.lathe([(0, 0), (.15, 0), (.16, .02), (.14, .06), (.10, .07), (0, .07)], BRASS, 'Metal', (0, 0, .055), (90, 0, 0))
    h = m.part('Handle', (0, 0, .12)); h.tube([(0, 0, .12), (0, .20, .145), (0, .40, .16)], [.030, .022, .020], STEEL, 'Metal', 14, curve=3); h.lathe([(0, -.07), (.045, -.06), (.062, 0), (.045, .06), (0, .07)], 'e0303a', 'Glaze', (0, .45, .165), curve=3)


def gates():
    """Farm gate with a chain and padlock that can burst, plus fences."""
    m = Model('Gate', 'Props', aodist=.6)
    for s in (-1, 1):
        m.box((.46, 2.6, .46), WOOD, 'Wood', (s * 1.98, 1.30, 0), bevel=.05, seg=3); m.box((.62, .34, .62), STONE, 'Rock', (s * 1.98, .12, 0), bevel=.05, seg=2)
        for y in (.62, 1.95): m.box((.50, .10, .50), STEELD, 'Metal', (s * 1.98, y, 0), bevel=.018, seg=2)
        m.box((.60, .10, .60), WOODD, 'Wood', (s * 1.98, 2.62, 0), bevel=.03, seg=2); m.lathe([(.40, 0), (.36, .05), (.05, .34), (0, .36)], BEET, 'Wood', (s * 1.98, 2.67, 0), (0, 45, 0), seg=4, smooth=False); m.ball(.06, BRASS, 'Metal', (s * 1.98, 3.04, 0))
    for s, nm in ((-1, 'DoorL'), (1, 'DoorR')):
        d = m.part(nm, (s * 1.74, 0, 0))
        for i in range(6):
            x, h = s * (1.60 - i * .283), 1.78 + .62 * math.sin((i + .6) / 6 * math.pi * .5)
            d.box((.272, h, .075), WOODL, 'Wood', (x, .10 + h / 2, 0), bevel=.022, seg=2, vary=.12, grain=1); d.box((.272 * .72, .10, .07), WOODL, 'Wood', (x, .12 + h, 0), bevel=.03, seg=2)
            for y in (.48, 1.52): d.ball(.017, '30333c', 'Metal', (x, y, -.108)); d.ball(.017, '30333c', 'Metal', (x, y, .046))
        for y in (.48, 1.52): d.plank((1.68, .17, .07), WOOD, (s * .895, y, -.068), bevel=.02, seg=2); d.box((.80, .075, .016), '3a3d46', 'Metal', (s * 1.34, y, .046), bevel=.006); d.ball(.045, '3a3d46', 'Metal', (s * .93, y, .046), scale=(1, 1, .3)); d.cyl(.042, .22, '3a3d46', 'Metal', (s * 1.745, y, .02), bevel=.008)
        d.beam((s * 1.62, .56, -.068), (s * .18, 1.44, -.068), .068, WOOD, square=True)
    # chain in two halves, so each can whip away when it breaks
    for s, nm in ((-1, 'ChainL'), (1, 'ChainR')):
        c = m.part(nm, (s * 1.76, 1.55, .14))
        n = 13
        for i in range(n):
            t = i / n; x = s * 1.76 * (1 - t); y = 1.55 - math.sin(t * math.pi / 2) * .40 - .03 * t
            ang = math.degrees(math.atan2(-math.cos(t * math.pi / 2) * .63, -s * 1.76)) if s < 0 else math.degrees(math.atan2(-math.cos(t * math.pi / 2) * .63, -1.76))
            c.tube([(x + math.cos(a) * .088 * math.cos(math.radians(ang)) - math.sin(a) * .046 * math.sin(math.radians(ang)) * (i % 2), y + math.cos(a) * .088 * math.sin(math.radians(ang)) + math.sin(a) * .046 * math.cos(math.radians(ang)) * (i % 2), .15 + math.sin(a) * .046 * (1 - i % 2)) for a in [k / 12 * math.tau for k in range(12)]], .0155, '4a4e5a', 'Metal', 8, closed=True)
    l = m.part('Lock', (0, 1.10, .17))
    l.box((.36, .32, .13), BRASS, 'Metal', (0, .90, .19), bevel=.055, seg=4); l.box((.30, .26, .14), 'f5cf7a', 'Metal', (0, .90, .19), bevel=.04, seg=3); l.torus(.10, .027, STEEL, 'Metal', (0, 1.065, .19), (90, 0, 0), seg=28, rs=12, scale=(1, 1, 1.15)); l.cyl(.036, .02, DARK, 'Rubber', (0, .925, .262), (90, 0, 0)); l.box((.026, .085, .02), DARK, 'Rubber', (0, .878, .262), bevel=0)
    for x in (-.13, .13):
        for y in (.79, 1.01): l.ball(.013, STEELD, 'Metal', (x, y, .262))

    # Three rough rails on leaning posts, 3 m long.
    m = Model('Fence', 'Props', aodist=.4); r = random.Random(8)
    m.box((.17, 1.36, .15), WOOD, 'Wood', (-1.5, .56, 0), (2, 0, 3), bevel=.035, seg=2, grain=1)
    for y in (.30, .66, 1.00): m.box((3.12, .135, .065), WOODL, 'Wood', (0, y + r.uniform(-.03, .03), .085), (0, 0, r.uniform(-1.6, 1.6)), bevel=.026, seg=2, jit=.010, vary=.14, grain=0)
    for y in (.30, .66, 1.00): m.ball(.018, '3a3d46', 'Metal', (-1.5, y, .122))
    m = Model('FencePost', 'Props', aodist=.4); m.box((.17, 1.36, .15), WOOD, 'Wood', (0, .56, 0), (-2, 8, -2), bevel=.035, seg=2, grain=1)

    # hay: plump bales tied with twine
    def bale(m, w, h, d, at, r, tw=True):
        m.box((w, h, d), mixc(hexc(HAY), hexc('e8cc7a'), r.random() * .6), 'Hay', at, (0, r.uniform(-1.5, 1.5), 0), bevel=.085, seg=3, sub=0, vary=.07, wear=1.08)
        if tw:
            for s in (-1, 1): m.box((.030, h + .012, d + .012), '9a6a2a', 'Cloth', (at[0] + s * w * .24, at[1], at[2]), bevel=.010)
    m = Model('HayWall', 'Props', aodist=1.2); r = random.Random(9)
    for row in range(5):
        for k in range(5 if row % 2 else 4):
            w = 1.0 if not (row % 2 and k in (0, 4)) else .5
            x = -2 + (k + .5) if not row % 2 else (-1.75 if k == 0 else 1.75 if k == 4 else -2 + k)
            bale(m, w * .992, .79, 1.0 + r.uniform(-.09, .07), (x, .40 + row * .79, r.uniform(-.035, .035)), r, w > .6)
    for i in range(46):
        x, y, s = r.uniform(-1.9, 1.9), r.choice([.79 * k + .02 for k in range(1, 6)]), r.choice((-1, 1))
        m.tube([(x, y, s * .46), (x + r.uniform(-.08, .08), y + r.uniform(.0, .06), s * r.uniform(.54, .62)), (x + r.uniform(-.14, .14), y - r.uniform(0, .10), s * r.uniform(.60, .70))], [.009, .007, .002], 'e8cc7a', 'Hay', 4, exact=True)
    m = Model('HayBale', 'Props', aodist=.5); bale(m, 1.2, .75, .8, (0, .375, 0), random.Random(1))
    m = Model('HayRoll', 'Props', aodist=.6)
    m.lathe([(0, -.62), (.62, -.62), (.70, -.56), (.72, -.48), (.72, .48), (.70, .56), (.62, .62), (0, .62)], HAY, 'Hay', (0, .70, 0), (0, 0, 90))
    for s in (-1, 1): m.tube([(s * .625, .70 + math.sin(t * .42) * t * .0145, math.cos(t * .42) * t * .0145) for t in range(4, 44)], .016, 'a87c30', 'Hay', 6, exact=True)
    for x in (-.3, 0, .3): m.torus(.722, .012, '9a6a2a', 'Cloth', (x, .70, 0), (0, 0, 90), seg=44, rs=6)


def ritual():
    """Standing stones, the well and the soul pylons."""
    for i in range(3):
        m = Model(f'Stone{i}', 'Props', aodist=.8)
        r = random.Random(i + 3); H = (3.1, 2.7, 3.5)[i]
        m.rock((1.35, H, .95), STONEL, (0, H * .42, -.18), (3, 8, 2), cuts=16, seed=140 + i, boxy=.75, bevel=.04, keep=.8); m.rock((.9, H * .5, .7), STONE, (.62, H * .18, -.05), (0, 30, -8), seed=150 + i, boxy=.7, bevel=.03); m.rock((.8, H * .36, .7), STONE, (-.62, H * .12, .1), (0, 70, 8), seed=160 + i, boxy=.7, bevel=.03)
        m.lathe([(0, 0), (.16, .0), (.30, .06), (.36, .14), (.35, .18), (.30, .17), (.20, .09), (0, .06)], STONE, 'Rock', (0, .74, .46)); m.rock((.5, .6, .5), STONE, (0, .45, .34), seed=170 + i, boxy=.8, bevel=.02)      # cradle
        g = m.part('Glow', (0, 1.2, .4))
        g.torus(.31, .020, 'b7a8ff', 'Emit', (0, .925, .46), seg=32, rs=8, vary=0)
        for k in range(8):
            x, y = r.uniform(-.12, .12), 1.12
            pts = []
            for j in range(7):
                pts.append((x, y, .355 - max(0, y - 1) * .045 - abs(x) * .20)); x += r.uniform(-.15, .15); y += r.uniform(.12, H * .105) * (1 if k < 5 else -.9)
            g.tube(pts, [.017, .020, .017, .014, .011, .007, .002], '9d8cff', 'Emit', 6, vary=0)

    # The well: a real shaft in the middle of a cracked stone floor. Twelve cap wedges lift out when it opens.
    m = Model('PortalBase', 'Props', aodist=1)
    r = random.Random(5)
    for ring_, (R, n) in enumerate(((2.10, 12), (3.15, 17), (4.25, 23), (5.35, 28))):
        for i in range(n):
            a = (i + r.uniform(-.06, .06) + (ring_ % 2) * .5) / n * 360
            m.box((2 * math.pi * R / n * .95, .36 - ring_ * .05, 1.04), mixc(hexc(STONE), hexc(STONEL), r.random()), 'Rock', (math.sin(math.radians(a)) * R, .1 - ring_ * .012 + r.uniform(-.025, .025), math.cos(math.radians(a)) * R), (r.uniform(-1.8, 1.8), a, r.uniform(-1.8, 1.8)), bevel=.04, seg=2)
    for i in range(16): a = i / 16 * 360; m.box((.60, .34, .40), mixc(hexc(STONE), hexc(STONEL), r.random()), 'Rock', (math.sin(math.radians(a)) * 1.50, .40, math.cos(math.radians(a)) * 1.50), (r.uniform(-2, 2), a, 0), bevel=.045, seg=2)
    m.lathe([(2.7, .0), (1.3, .03)], '5a554c', 'Rock')      # grout under the stones, over the hole in the ground
    m.lathe([(1.42, .30), (1.30, .3), (1.30, -2.7), (1.42, -2.7), (1.42, .30)], '8d8678', 'Rock', colorfn=lambda c, b: mixc(hexc('1a1430'), b, max(0, min(1, (c.y + 2.3) / 2.5))))
    for k in range(5):
        for i in range(9): a = (i + (k % 2) * .5) / 9 * 360; m.box((.86, .44, .10), mixc(hexc('2a2340'), hexc('a49c8c'), max(0, 1 - k * .26) * r.uniform(.8, 1)), 'Rock', (math.sin(math.radians(a)) * 1.29, .05 - k * .48, math.cos(math.radians(a)) * 1.29), (0, a, 0), bevel=.03)
    v = m.part('Vortex', (0, -2.2, 0)); v.lathe([(0, -.10), (.5, -.06), (1.0, .0), (1.29, .10)], '7a4cff', 'Vortex', (0, -2.2, 0))
    for i in range(12):
        a0, a1 = i / 12 * math.tau, (i + 1) / 12 * math.tau; am = (a0 + a1) / 2
        c = m.part(f'Cap{i}', (math.sin(am) * .75, .50, math.cos(am) * .75))
        arc = [(math.sin(a0 + (a1 - a0) * k / 3) * 1.34, math.cos(a0 + (a1 - a0) * k / 3) * 1.34) for k in range(4)]; inn = [(math.sin(a1) * .34, math.cos(a1) * .34), (math.sin(a0) * .34, math.cos(a0) * .34)]
        b = bmesh.new(); f = b.faces.new([b.verts.new((x, .46, z)) for x, z in arc + inn]); ex = bmesh.ops.extrude_face_region(b, geom=[f]); bmesh.ops.translate(b, verts=[q for q in ex['geom'] if isinstance(q, bmesh.types.BMVert)], vec=(0, .17, 0)); bmesh.ops.recalc_face_normals(b, faces=b.faces)
        es = [e for e in b.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .6]; lt = set(bmesh.ops.bevel(b, geom=es, offset=.022, segments=2, profile=.5, affect='EDGES')['faces'])
        c.add(b, mixc(hexc(STONE), hexc(STONEL), r.random()), 'Rock', light=lt)
    c = m.part('CapHub', (0, .55, 0)); c.lathe([(0, .44), (.33, .44), (.345, .46), (.345, .64), (.32, .68), (0, .70)], STONEL, 'Rock'); beets.bulb(c, 28, pos=(0, .69, 0), scale=(1.3, .35, 1.3), fn=lambda q, b: hexc(BRASS), mat='Metal')
    for k in range(6):      # one branching crack towards each stone, lit when that stone wakes
        g = m.part(f'Crack{k}', (0, .3, 0))
        a = math.radians(k * 60 + 30); R = 1.72; pts = []
        while R < 6.1: pts.append((math.cos(a) * R, .315 - (R - 1.7) * .038, math.sin(a) * R)); R += r.uniform(.35, .6); a += r.uniform(-.09, .09)
        g.tube(pts, [.05] * (len(pts) - 1) + [.02], 'a796ff', 'Emit', 6, flat=.4, vary=0)
        for p0 in pts[1::2]:
            b0 = math.atan2(p0[2], p0[0]) + r.choice((-1, 1)) * .12; R = math.hypot(p0[0], p0[2]); br = [p0]
            for q in range(4): R += r.uniform(.15, .4); b0 += math.copysign(r.uniform(.05, .13), b0 - math.atan2(p0[2], p0[0])); br.append((math.cos(b0) * R, .315 - (R - 1.7) * .038, math.sin(b0) * R))
            g.tube(br, [.032, .028, .022, .015, .004], '8f7cf5', 'Emit', 6, flat=.4, vary=0)
    g = m.part('Glow', (0, .585, 0)); g.torus(1.50, .040, 'd6ccff', 'Emit', (0, .585, 0), seg=48, rs=8, vary=0)

    m = Model('SoulPylon', 'Props', aodist=1)
    m.lathe([(1.15, 0), (1.18, .05), (1.18, .22), (1.10, .28), (.86, .28), (.82, .46), (.74, .52), (0, .52)], STONE, 'Rock'); m.lathe([(.52, 0), (.48, .3), (.40, 2.4), (.34, 3.9), (.40, 4.0), (.46, 4.12), (.40, 4.22), (0, 4.24)], STONEL, 'Rock', (0, .5, 0), seg=8, smooth=False)
    for y in (1.2, 2.5, 3.8): m.torus(.515 - y * .042, .045, BRASS, 'Metal', (0, y, 0), seg=32, rs=10)
    for i in range(4): a = i * 1.571 + .785; m.tube([(math.cos(a) * .30, 4.45, math.sin(a) * .30), (math.cos(a) * .72, 4.68, math.sin(a) * .72), (math.cos(a) * .86, 5.15, math.sin(a) * .86), (math.cos(a) * .60, 5.68, math.sin(a) * .60), (math.cos(a) * .36, 5.86, math.sin(a) * .36)], [.11, .10, .085, .055, .015], BRASS, 'Metal', 16, curve=4)
    m.lathe([(0, 0), (.16, .0), (.30, .06), (.36, .14), (.35, .18), (.30, .17), (.20, .09), (0, .06)], STONE, 'Rock', (0, .98, .66)); m.box((.26, .5, .34), STONE, 'Rock', (0, .76, .60), bevel=.05, seg=2)
    o = m.part('Orb', (0, 5.1, 0)); o.ball(.44, '8ad8ff', 'Emit', (0, 5.1, 0), sub=4, vary=0); o.torus(.60, .022, 'd6f4ff', 'Emit', (0, 5.1, 0), (24, 0, 12), seg=40, rs=8, vary=0)


def machines():
    """The mine lift: a head frame that stays put and a cage that really travels."""
    m = Model('Elevator', 'Props', aodist=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box((.26, 5.4, .26), WOOD, 'Wood', (sx * 1.72, 2.7, sz * 1.72), bevel=.04, seg=2, grain=1); m.box((.5, .3, .5), STONE, 'Rock', (sx * 1.72, .10, sz * 1.72), bevel=.05, seg=2); m.box((.30, .10, .30), STEELD, 'Metal', (sx * 1.72, 3.9, sz * 1.72), bevel=.015)
    for s in (-1, 1): m.plank((3.95, .26, .24), WOODL, (0, 5.15, s * 1.72), bevel=.03, seg=2); m.plank((.24, .26, 3.95), WOODL, (s * 1.72, 5.15, 0), bevel=.03, seg=2)
    for s in (-1, 1): m.beam((s * 1.72, 3.2, -1.72), (s * 1.72, 5.0, 1.0), .075, WOODD, square=True); m.beam((s * 1.72, 3.2, 1.72), (s * 1.72, 5.0, -1.0), .075, WOODD, square=True)
    m.beam((-1.72, 3.2, -1.72), (1.0, 5.0, -1.72), .075, WOODD, square=True); m.beam((1.72, 3.2, -1.72), (-1.0, 5.0, -1.72), .075, WOODD, square=True)
    for s in (-1, 1):      # tin roof
        for i in range(9): m.box((.50, .05, 2.45), '8d94a0' if i % 2 else '9aa2ae', 'Metal', (-2.0 + i * .50, 6.0, s * 1.02), (s * 27, 0, 0), bevel=.012)
    m.beam((-2.2, 6.56, 0), (2.2, 6.56, 0), .07, WOODD)
    for s in (-1, 1): m.prism([(-1.75, 0), (1.75, 0), (0, 1.10)], .07, 'a8452c', 'Wood', (s * 1.78, 5.30, 0), (0, 90, 0))
    m.lathe([(0, -.09), (.40, -.09), (.52, -.11), (.54, -.08), (.47, -.04), (.47, .04), (.54, .08), (.52, .11), (.40, .09), (0, .09)], STEELD, 'Metal', (0, 5.15, 0), (0, 0, 90)); m.beam((-1.72, 5.15, 0), (1.72, 5.15, 0), .07, BRASS, 'Metal')
    for i in range(4):      # plank apron round the shaft mouth
        for s in (-1, 1): m.plank((.31, .12, 5.1), WOODL, (s * (1.46 + i * .315), .05, 0), bevel=.02); m.plank((2.62, .12, .31), WOODL, (0, .05, s * (1.46 + i * .315)), bevel=.02)
    for z in (-1.72,): m.plank((3.3, .16, .08), WOOD, (0, 1.0, z)); m.plank((3.3, .16, .08), WOOD, (0, .5, z))
    for s in (-1, 1): m.plank((.08, .16, 3.3), WOOD, (s * 1.72, 1.0, 0)); m.plank((.08, .16, 3.3), WOOD, (s * 1.72, .5, 0))
    m.text('ROOT HOLLOW', .30, '2a1a12', (0, 4.72, 1.775), (0, 180, 0), .014); m.plank((2.6, .46, .06), WOODL, (0, 4.72, 1.74), bevel=.02, seg=2)

    m = Model('Cage', 'Props', aodist=.8)      # 2.4 m square, floor at 0, open at the front behind two sliding gates
    for i in range(7): m.plank((2.36, .10, .325), WOODL, (0, -.02, -1.0 + i * .333), bevel=.02, seg=2)
    for s in (-1, 1): m.box((.08, .16, 2.4), STEELD, 'Metal', (s * 1.18, -.04, 0), bevel=.02); m.box((2.4, .16, .08), STEELD, 'Metal', (0, -.04, s * 1.18), bevel=.02); m.box((.08, .12, 2.4), STEELD, 'Metal', (s * 1.18, 2.62, 0), bevel=.02); m.box((2.4, .12, .08), STEELD, 'Metal', (0, 2.62, s * 1.18), bevel=.02)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box((.10, 2.7, .10), STEELD, 'Metal', (sx * 1.16, 1.3, sz * 1.16), bevel=.02, seg=2)
    for i in range(6): m.plank((2.4, .05, .38), '8d94a0', (0, 2.70, -1.0 + i * .40)) if False else m.box((2.4, .04, .385), '8d94a0', 'Metal', (0, 2.70, -1.0 + i * .40), bevel=.01)
    for s in (-1, 1):      # wire mesh sides
        for k in range(9): m.beam((s * 1.16, .04, -1.1 + k * .275), (s * 1.16, 2.58, -1.1 + k * .275), .0085, '7c8490', 'Metal')
        for k in range(8): m.beam((s * 1.16, .3 + k * .3, -1.12), (s * 1.16, .3 + k * .3, 1.12), .0085, '7c8490', 'Metal')
    for k in range(9): m.beam((-1.1 + k * .275, .04, -1.16), (-1.1 + k * .275, 2.58, -1.16), .0085, '7c8490', 'Metal')
    for k in range(8): m.beam((-1.12, .3 + k * .3, -1.16), (1.12, .3 + k * .3, -1.16), .0085, '7c8490', 'Metal')
    m.tube([(0, 2.7, 0), (0, 3.0, 0)], .05, BRASS, 'Metal', 12); q = m.part('Rope', (0, 2.95, 0)); q.tube([(0, 2.95, 0), (0, 3.95, 0)], .032, '6a5a44', 'Cloth', 10, exact=True)
    m.box((.20, .34, .08), STEELD, 'Metal', (.86, 1.25, -1.10), bevel=.02, seg=2); m.ball(.045, '58e06a', 'Emit', (.86, 1.33, -1.06)); m.ball(.045, 'e0403a', 'Emit', (.86, 1.20, -1.06))
    m.cyl(.11, .05, DARK, 'Metal', (0, 2.56, 0), r2=.05); m.lathe([(.07, 0), (.085, -.06), (.06, -.13), (0, -.15)], 'ffc24a', 'Emit', (0, 2.54, 0), curve=2)
    for s, nm in ((-1, 'GateL'), (1, 'GateR')):
        g = m.part(nm, (s * 1.12, 0, 1.16))
        for k in range(5): g.beam((s * (1.10 - k * .262), .06, 1.16), (s * (1.10 - k * .262), 1.9, 1.16), .017, BRASS, 'Metal')
        for y in (.08, 1.0, 1.88): g.beam((s * 1.12, y, 1.16), (s * .04, y, 1.16), .024, BRASS, 'Metal')
        g.beam((s * 1.10, .1, 1.16), (s * .05, .98, 1.16), .013, BRASS, 'Metal'); g.beam((s * 1.10, 1.86, 1.16), (s * .05, 1.02, 1.16), .013, BRASS, 'Metal')

    m = Model('LiftRails', 'Props', aodist=1)      # the cave end: guide rails hanging from the roof
    for sx in (-1, 1):
        for sz in (-1, 1): m.box((.20, 25, .20), '5a3f28', 'Wood', (sx * 1.42, 12.4, sz * 1.42), bevel=.03, grain=1); m.box((.5, .34, .5), STONE, 'Rock', (sx * 1.45, .10, sz * 1.45), bevel=.05, seg=2)
    for k in range(6):
        y = 4.2 + k * 3.9
        for s in (-1, 1): m.box((3.0, .18, .14), WOODD, 'Wood', (0, y, s * 1.46), bevel=.025); m.box((.14, .18, 3.0), WOODD, 'Wood', (s * 1.46, y, 0), bevel=.025)
        m.ball(.085, 'ffc24a', 'Emit', (1.30, y - .16, 1.30), vary=0); m.cyl(.10, .05, DARK, 'Metal', (1.30, y - .05, 1.30), r2=.03)
    for i in range(8): m.plank((3.6, .10, .30), WOODL, (0, -.02, 1.45 + i * .31), bevel=.02) if i < 3 else None
    m = Model('Shaft', 'Props', aodist=2)      # timbered pit under the lift, 10 m deep
    r = random.Random(2)
    for q in range(4):
        M = Matrix.Rotation(q * math.pi / 2, 4, 'Y')
        for k in range(12): m.box((3.2, .86, .14), mixc(hexc('6b4a2e'), hexc('3a2818'), k / 12 * .8 + r.random() * .2), 'Wood', matrix=M @ Matrix.Translation((0, -.42 - k * .88, 1.56)), bevel=.03, vary=.10, grain=0)
        m.box((3.5, 10.9, .05), '1c130c', 'Rock', matrix=M @ Matrix.Translation((0, -5.45, 1.67)), bevel=0)
        for x in (-1.38,): m.box((.20, 10.6, .20), '4a3220', 'Wood', matrix=M @ Matrix.Translation((x, -5.3, 1.38)), bevel=.03, grain=1)
        for k in range(3): m.box((3.0, .20, .16), '4a3220', 'Wood', matrix=M @ Matrix.Translation((0, -2.2 - k * 3.2, 1.42)), bevel=.03)
        if q % 2 == 0:
            for k in range(3): m.ball(.09, 'ffc24a', 'Emit', M @ Vector((1.0, -1.6 - k * 3.2, 1.40)), vary=0); m.cyl(.11, .05, DARK, 'Metal', M @ Vector((1.0, -1.49 - k * 3.2, 1.40)), r2=.03)
    m.box((3.4, .2, 3.4), '1a120c', 'Rock', (0, -10.6, 0), bevel=0)


def dressing():
    """Things that make it feel lived in."""
    m = Model('Lantern', 'Props', aodist=.4)
    m.box((.20, 3.4, .20), WOOD, 'Wood', (0, 1.6, 0), bevel=.04, seg=2, grain=1); m.box((.15, .15, 1.45), WOOD, 'Wood', (0, 3.05, .55), bevel=.03, seg=2); m.beam((0, 2.4, .05), (0, 3.0, .65), .055, WOODD, square=True); m.tube([(0, 3.0, 1.05), (0, 2.84, 1.05)], .011, DARK, 'Metal', 8); m.lathe([(.14, 0), (.16, .03), (.03, .13), (0, .13)], BEET, 'Wood', (0, 3.30, 0), (0, 45, 0), seg=4, smooth=False)
    def lamp(m, x, y, z, k=1.0):
        m.lathe([(0, .30), (.035, .29), (.05, .25), (.175, .17), (.18, .15), (0, .15)], DARK, 'Metal', (x, y, z), scale=(k,) * 3); m.lathe([(0, -.17), (.09, -.16), (.12, -.12), (.12, -.10), (0, -.10)], DARK, 'Metal', (x, y, z), scale=(k,) * 3)
        m.lathe([(0, -.10), (.085, -.09), (.115, .02), (.105, .12), (.08, .15), (0, .15)], 'ffc24a', 'Emit', (x, y, z), curve=2, scale=(k,) * 3, vary=0)
        for i in range(4): a = i * 1.571 + .4; m.tube([(x + math.cos(a) * .105 * k, y - .12 * k, z + math.sin(a) * .105 * k), (x + math.cos(a) * .135 * k, y + .02 * k, z + math.sin(a) * .135 * k), (x + math.cos(a) * .125 * k, y + .15 * k, z + math.sin(a) * .125 * k)], .009 * k, DARK, 'Metal', 8, curve=2)
    lamp(m, 0, 2.58, 1.05)
    m = Model('WallLamp', 'Props', aodist=.2); m.box((.12, .24, .04), DARK, 'Metal', (0, 0, 0), bevel=.016, seg=2); m.tube([(0, .05, .01), (0, .15, .09), (0, .16, .17), (0, .11, .20)], .013, DARK, 'Metal', 10, curve=4); lamp(m, 0, -.09, .20, .72)

    m = Model('Barrel', 'Props', aodist=.4)
    prof = [(.330, .0), (.335, .02), (.375, .20), (.402, .38), (.410, .50), (.402, .62), (.375, .80), (.335, .98), (.330, 1.0)]
    N = 18; r = random.Random(4); tone = [r.uniform(-.10, .10) for _ in range(N)]
    vs, fs = [], []
    for q, y in prof:
        for i in range(N):
            for k, e in ((0, .012), (.12, 0), (.5, -.006), (.88, 0)): a = (i + k) / N * math.tau; vs.append((math.cos(a) * (q - e), y, math.sin(a) * (q - e)))
    C = N * 4
    for j in range(len(prof) - 1):
        for i in range(C): fs.append((j * C + i, j * C + (i + 1) % C, (j + 1) * C + (i + 1) % C, (j + 1) * C + i))
    m.poly(vs, fs, WOOD, 'Wood', vary=0, grain=1, colorfn=lambda c, b: tuple(max(0, min(1, v * (1 + tone[int((math.atan2(c.z, c.x) / math.tau % 1) * N + .02) % N]))) for v in b))
    for y, q in ((.11, .358), (.27, .388), (.73, .388), (.89, .358)): m.lathe([(q - .004, -.03), (q + .012, -.026), (q + .014, .026), (q - .002, .03)], '565c68', 'Metal', (0, y, 0))
    m.cyl(.325, .03, WOODL, 'Wood', (0, .955, 0)); m.cyl(.325, .03, WOODL, 'Wood', (0, .035, 0))

    m = Model('Bench', 'Props', aodist=.4)
    for z in (-.15, .0, .15): m.box((1.9, .065, .138), WOODL, 'Wood', (0, .48, z), bevel=.022, seg=2, vary=.12)
    for s in (-1, 1): m.box((.10, .46, .44), WOOD, 'Wood', (s * .70, .23, 0), bevel=.025, seg=2, taper=(1, .82)); m.box((.12, .06, .46), WOODD, 'Wood', (s * .70, .03, 0), bevel=.02)
    m.box((1.4, .07, .06), WOOD, 'Wood', (0, .22, 0), bevel=.018)

    m = Model('Scarecrow', 'Props', aodist=.5)
    m.tube([(0, 0, 0), (0, 2.1, 0)], .055, WOODD, 'Wood', 14); m.tube([(-.92, 1.68, -.02), (.92, 1.68, -.02)], .042, WOODD, 'Wood', 12)
    m.blend([('ball', (0, 1.42, 0), .28, (1.05, 1.25, .72)), ('ball', (0, 1.16, 0), .26, (1.05, .8, .75))] + [('limb', [(s * .12, 1.66, 0), (s * .45, 1.70, 0), (s * .76, 1.66, 0)], [.16, .115, .125]) for s in (-1, 1)], 'c8483a', 'Cloth', voxel=.02, tris=1800, colorfn=lambda c, b: hexc('f2e3c0') if (c.x * 9) % 1 < .16 or (c.y * 9) % 1 < .16 else b)
    m.blend([('ball', (0, 1.20, .02), .285, (1.04, .62, .80)), ('ball', (0, 1.42, .16), .16, (1.05, 1.2, .55))] + [('limb', [(s * .14, 1.08, 0), (s * .16, .85, 0), (s * .17, .62, 0)], [.16, .135, .145]) for s in (-1, 1)], '46729f', 'Cloth', voxel=.02, tris=1600)
    for s in (-1, 1): m.tube([(s * .12, 1.52, .20), (s * .16, 1.74, .10), (s * .14, 1.70, -.14)], .026, '46729f', 'Cloth', 10, flat=.5, curve=4); m.ball(.026, BRASS, 'Metal', (s * .12, 1.52, .235), scale=(1, 1, .5)); m.box((.13, .12, .02), 'e8b040', 'Cloth', (s * .10, 1.02 + s * .05, .222), (0, s * 12, s * 9), bevel=.008)
    r = random.Random(6)
    for s in (-1, 1):
        for k in range(16): a, q = r.uniform(0, 6.28), r.uniform(.02, .10); m.tube([(s * .74, 1.66, 0), (s * .86, 1.655 + math.sin(a) * q * .7, math.cos(a) * q * .7), (s * r.uniform(.96, 1.06), 1.63 + math.sin(a) * q * 1.6, math.cos(a) * q * 1.6)], [.016, .013, .003], HAY, 'Hay', 5, exact=True)
        for k in range(12): a, q = r.uniform(0, 6.28), r.uniform(.02, .11); m.tube([(s * .17, .66, 0), (s * .17 + math.cos(a) * q, .50, math.sin(a) * q), (s * .17 + math.cos(a) * q * 1.5, .38, math.sin(a) * q * 1.5)], [.016, .013, .003], HAY, 'Hay', 5, exact=True)
    m.blend([('ball', (0, 2.12, 0), .25, (1, 1.05, .95)), ('ball', (0, 1.92, 0), .12, (1, .8, 1))], 'e0c08a', 'Cloth', voxel=.018, tris=1100); m.torus(.125, .022, 'b5342c', 'Cloth', (0, 1.90, 0), seg=28, rs=8)
    beets.face(m, 2.14, .230, 1.9); m.lathe([(0, .30), (.12, .295), (.19, .26), (.205, .16), (.215, .03), (.25, .005), (.42, -.03), (.50, .0), (.49, .02), (.34, .01), (0, .02)], 'd9ab4a', 'Hay', (0, 2.27, 0), (-5, 0, 6), curve=2); m.lathe([(.213, .03), (.220, .035), (.214, .10), (.206, .10)], BEET, 'Cloth', (0, 2.27, 0), (-5, 0, 6))

    m = Model('Silo', 'Props', aodist=2)
    m.lathe([(1.95, 0), (2.0, .1), (2.0, .7), (1.92, .78)], STONE, 'Rock'); m.lathe([(1.85, .7), (1.85, 8.8)], 'b9c0ca', 'Metal', colorfn=lambda c, b: mixc(b, hexc('8f98a6'), .5 + .5 * math.sin(math.atan2(c.z, c.x) * 24)))
    for k in range(9): m.torus(1.86, .035, '98a1ae', 'Metal', (0, 1.2 + k * .92, 0), seg=48, rs=8)
    m.lathe([(2.0, 0), (2.02, .06), (1.88, .55), (1.45, 1.10), (.75, 1.52), (.20, 1.66), (0, 1.67)], RED, 'Metal', (0, 8.75, 0), curve=2); m.lathe([(.22, 0), (.22, .22), (.30, .24), (.02, .50), (0, .5)], CREAM, 'Metal', (0, 10.35, 0))
    for s in (-1, 1): m.beam((s * .24, .3, 2.0), (s * .24, 9.0, 2.0), .028, STEELD, 'Metal')
    for k in range(22): m.beam((-.24, .5 + k * .39, 2.0), (.24, .5 + k * .39, 2.0), .018, STEELD, 'Metal')
    beets.bulb(m, 32, pos=(1.30, 6.2, 1.33), rot=(0, 44, 0), scale=(6, 5.6, .5), mat='Glaze'); beets.greens(m, 7, 0, 1.5, .8, 8, (1.32, 6.65, 1.36), 4, 'Leafy', 1)

    m = Model('Minecart', 'Props', aodist=.6)
    m.box((1.10, .72, 1.5), '5a616d', 'Metal', (0, .72, 0), bevel=.07, seg=3, taper=1.14); m.box((.98, .05, 1.40), '3a2a1c', 'Wood', (0, 1.02, 0), bevel=0)
    for y in (.42, 1.06): m.box((1.22 if y > 1 else 1.08, .08, 1.66 if y > 1 else 1.46), '3f444e', 'Metal', (0, y, 0), bevel=.02) if y < 1 else [m.box((1.32, .08, .07), '3f444e', 'Metal', (0, y, s * .84), bevel=.018) for s in (-1, 1)] + [m.box((.07, .08, 1.74), '3f444e', 'Metal', (s * .62, y, 0), bevel=.018) for s in (-1, 1)]
    for sx in (-1, 1):
        for sz in (-1, 1): m.lathe([(0, -.05), (.20, -.05), (.22, -.03), (.22, .0), (.18, .01), (.18, .06), (0, .06)], '3f444e', 'Metal', (sx * .50, .22, sz * .48), (0, 0, 90 * sx)); m.ball(.05, BRASS, 'Metal', (sx * .57, .22, sz * .48))
    r = random.Random(7)
    for i in range(22): beets.bulb(m, 14, pos=(r.uniform(-.40, .40), 1.08 + r.uniform(-.04, .12), r.uniform(-.58, .58)), rot=(r.uniform(40, 130), r.uniform(0, 360), 0), scale=(.95,) * 3, mat='Paint', exact=True)
    m = Model('Rail', 'Props', aodist=.4)
    for i in range(6): m.box((1.6, .10, .22), WOODD, 'Wood', (0, .04, -1.5 + i * .6), (0, 3 * (-1) ** i, 0), bevel=.025, vary=.14)
    for s in (-1, 1): m.box((.07, .11, 3.6), '7c8490', 'Metal', (s * .50, .14, 0), bevel=.018, seg=2)


def barn():
    """Walk-in gambrel barn. 14 x 20 m, doors on +Z, back door on -Z."""
    m = Model('Barn', 'Props', aodist=1.6, ao=.6)
    W, D, H = 14, 20, 4.6
    prof = [(-W / 2 - .5, H - .25), (-W / 2 + 1.9, H + 3.3), (0, H + 5.0), (W / 2 - 1.9, H + 3.3), (W / 2 + .5, H - .25)]
    def gable(x):
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
            if x0 <= x <= x1: return y0 + (y1 - y0) * (x - x0) / (x1 - x0) - .1
        return H
    door = (0, 0, 4.4, 4.0)
    loft = [(-1.6, 6.3, .9, 1.3), (0, 6.3, 1.2, 1.7), (1.6, 6.3, .9, 1.3)]
    for z, sgn in ((D / 2, 0), (-D / 2, 180)):
        hl = [door] + ([(x, y, w, h) for x, y, w, h in loft] if sgn == 0 else [loft[1]])
        planks_wall(m, W, H, .09, RED, (0, 0, z), (0, sgn, 0), .45, hl, 1, gable)
        planks_wall(m, W - .3, H, .07, 'b98450', (0, 0, z - (.14 if sgn == 0 else -.14)), (0, sgn, 0), .5, hl, 2, gable)
        f = 1 if sgn == 0 else -1
        for x in (-2.35, 2.35): m.plank((.32, 4.2, .3), WHITE, (x, 2.1, z + f * .06))
        m.plank((5.0, .34, .3), WHITE, (0, 4.15, z + f * .06)); m.plank((W + .1, .26, .16), WHITE, (0, H + .55, z + f * .1))
        for x in (-W / 2, W / 2): m.plank((.36, H, .36), WHITE, (x, H / 2, z))
        for lx, ly, lw, lh in (loft if sgn == 0 else loft[1:2]):
            for s in (-1, 1): m.plank((.12, lh + .2, .18), WHITE, (lx + s * lw / 2, ly + lh / 2, z + f * .08)); m.plank((lw + .24, .12, .18), WHITE, (lx, ly + (lh if s > 0 else 0), z + f * .08))
            m.plank((.06, lh, .06), WHITE, (lx, ly + lh / 2, z)); m.plank((lw, .06, .06), WHITE, (lx, ly + lh / 2, z))
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]): m.beam((x0, y0 + .1, z + f * .45), (x1, y1 + .1, z + f * .45), .14, WHITE, square=True)
        # open door leaves
        for s in (-1, 1):
            for i in range(5): m.plank((.07, 3.8, .42), RED, (s * 2.55 + s * .05, 1.95, z + f * (.4 + i * .44)), (0, 0, 0))
            for y in (.5, 3.3): m.plank((.1, .2, 2.2), WHITE, (s * 2.68, y, z + f * 1.28))
            m.beam((s * 2.68, .55, z + f * .25), (s * 2.68, 3.25, z + f * 2.3), .08, WHITE, square=True)
    win = [(-6, 1.5, 1.2, 1.4), (0, 1.5, 1.2, 1.4), (6, 1.5, 1.2, 1.4)]
    for x, rt in ((-W / 2, -90), (W / 2, 90)):
        planks_wall(m, D, H, .09, RED, (x, 0, 0), (0, rt, 0), .45, win, 3)
        planks_wall(m, D - .3, H, .07, 'b98450', (x - math.copysign(.14, x), 0, 0), (0, rt, 0), .5, win, 4)
        for z in (-D / 4, D / 4): m.plank((.2, H, .28), WHITE, (x + math.copysign(.05, x), H / 2, z))
        for wz, wy, ww, wh in win:
            for s in (-1, 1): m.plank((.2, wh + .2, .12), WHITE, (x, wy + wh / 2, wz + s * ww / 2)); m.plank((.2, .12, ww + .24), WHITE, (x, wy + (wh if s > 0 else 0), wz))
            m.plank((.06, wh, .06), WHITE, (x, wy + wh / 2, wz)); m.plank((.06, .06, ww), WHITE, (x, wy + wh / 2, wz))
    # roof sheets
    for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
        L = math.hypot(x1 - x0, y1 - y0); ang = math.degrees(math.atan2(y1 - y0, x1 - x0))
        m.box((L + .22, .05, D + 1.1), '8a6238', 'Wood', ((x0 + x1) / 2, (y0 + y1) / 2 + .06, 0), (0, 0, ang), bevel=0)
        for i in range(22): m.box((L + .1, .1, (D + 1.2) / 22 * .96), '8d8f9a', 'Metal', ((x0 + x1) / 2, (y0 + y1) / 2 + .14 + (i % 2) * .035, -D / 2 - .6 + (i + .5) * (D + 1.2) / 22), (0, 0, ang), bevel=.02, vary=.06)
    # interior frames, floor
    for z in (-6.5, -2.2, 2.2, 6.5):
        for s in (-1, 1): m.plank((.3, H, .3), WOODD, (s * (W / 2 - .35), H / 2, z)); m.beam((s * (W / 2 - .35), H - 1.4, z), (s * (W / 2 - 1.9), H + .1, z), .1, WOODD, square=True)
        m.plank((W - .5, .3, .28), WOODD, (0, H + .12, z))
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]): m.beam((x0 * .95, y0 - .12, z), (x1 * .95, y1 - .12, z), .11, WOODD, square=True)
    for i in range(28): m.plank((.48, .12, D - .1), '7a5636', (-W / 2 + .25 + i * .5, .03, 0), vary=.16)


if __name__ == '__main__':
    reset(); build()
    finish_all(os.path.join(ROOT, 'blender', 'props.blend'), sys.argv[-1] if sys.argv[-1].endswith('.png') else None)
