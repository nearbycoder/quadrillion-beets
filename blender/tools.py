"""Hand tools, gadgets and robots."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *
import beets

WOOD, WOODD, STEEL, STEELD = 'b07a45', '6e4526', 'b4bcc7', '4b515b'
BEET, TEAL, CREAM, BRASS, DARK = 'a3205a', '1f8a8c', 'f3e6c9', 'e0a93e', '2b2d35'
GLOVE, GLOVED, DENIM = 'ecb54c', 'b97a24', '3f6fa8'


def ring(n, R, o=0.0):
    return [(math.cos(i / n * math.tau + o) * R, math.sin(i / n * math.tau + o) * R) for i in range(n)]


def leather(c, b):
    """Glove leather: worn pale on the knuckles, darker towards the palm."""
    n = noise.noise(Vector((c.x * 40, c.y * 40, c.z * 40)))
    return mixc(mixc(hexc(GLOVE), hexc(GLOVED), max(0, min(1, .35 + c.z * 14)) * .55), hexc('ffdc8a'), max(0, n) * .35)


def sleeve(m, a, b, r=.04):
    """Ribbed cuff and a denim sleeve from the wrist a towards the elbow b."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    m.tube([a - d * .012, a + d * .004, a + d * .03, a + d * .046], [r * .92, r * 1.04, r * 1.08, r * .98], BEET, 'Cloth', 20)
    for k in range(3): m.tube([a + d * (.004 + k * .013), a + d * (.011 + k * .013)], r * 1.13, 'bd3a72', 'Cloth', 20)
    m.tube([a + d * .04, a + d * .05, a + d * .12, b.lerp(a, .4), b], [r * 1.12, r * 1.2, r * 1.17, r * 1.3, r * 1.45], DENIM, 'Cloth', 20)
    m.tube([a + d * .052, a + d * .066], r * 1.25, '5a8cc4', 'Cloth', 20)


def tools():
    # Gloved hand for the first-person view, palm forward, fingers up (+Y).
    m = Model('Hand', 'Tools', aodist=.06, ao=.6, angle=80)
    sh = [('ball', (0, .048, 0), .046, (1.12, 1.12, .55)), ('ball', (0, .012, 0), .038, (1, .9, .62))]
    for x, l in ((-.040, .078), (-.0135, .094), (.0135, .089), (.039, .068)):
        sh.append(('limb', [(x * .9, .072, -.002), (x * 1.16, .082 + l * .45, .004), (x * 1.3, .082 + l * .8, .019), (x * 1.34, .082 + l, .040)], [.0155, .0145, .0135, .0122]))
    sh.append(('limb', [(-.026, .018, .004), (-.060, .040, .016), (-.078, .068, .030), (-.084, .092, .044)], [.0195, .0180, .0158, .0135]))
    m.blend(sh, GLOVE, 'Cloth', voxel=.0027, smooth=3, tris=3200, colorfn=leather)
    for x in (-.026, 0, .026): m.tube([(x * .8, .038, -.0245), (x * 1.02, .062, -.0265), (x * 1.15, .082, -.020)], [.0012, .0022, .0012], GLOVED, 'Cloth', 8, curve=3, vary=0)
    sleeve(m, (0, -.018, 0), (0, -.34, -.03), .036)

    # The same glove closed around a handle that runs along Y. The sleeve leaves towards -Z.
    m = Model('Grip', 'Tools', aodist=.06, ao=.6, angle=80)
    sh = [('ball', (-.034, 0, -.012), .034, (.62, 1.25, 1.05)), ('ball', (-.024, 0, -.040), .034, (.85, 1.05, .9))]
    for k, y in enumerate((.039, .0135, -.0125, -.037)):
        q = 1 - .04 * abs(k - 1)
        sh.append(('limb', [(-.036, y, .004), (-.020, y, .034 * q), (.012, y, .036 * q), (.032, y, .012), (.024, y, -.010)], [.0150, .0150, .0146, .0135, .0118]))
    sh.append(('limb', [(-.026, .020, -.040), (.004, .044, -.036), (.028, .050, -.014), (.030, .048, .012)], [.0175, .0165, .0150, .0128]))
    m.blend(sh, GLOVE, 'Cloth', voxel=.0027, smooth=3, tris=3000, colorfn=leather)
    sleeve(m, (-.022, -.002, -.072), (-.03, -.02, -.42), .034)

    m = Model('Pitchfork', 'Tools', aodist=.12)
    m.tube([(0, -.78, 0), (0, -.76, 0), (.002, -.2, 0), (-.002, .2, 0), (0, .40, 0)], [.014, .021, .0185, .0185, .0175], WOOD, 'Wood', 16, grain=1)
    for y in (-.70, -.62): m.tube([(0, y, 0), (0, y + .05, 0)], .0215, '8a2a4c', 'Cloth', 16)
    m.lathe([(.0185, 0), (.0235, .004), (.0235, .022), (.0205, .026), (.019, .10), (.0135, .13), (.012, .15)], STEELD, 'Metal', (0, .37, 0)); m.ball(.0055, BRASS, 'Metal', (0, .415, .021))
    m.tube([(0, .50, 0), (0, .525, 0)], [.014, .012], STEEL, 'Metal', 12)
    for s in (-1, 1): m.tube([(0, .515, 0), (s * .045, .512, 0), (s * .10, .522, .002), (s * .132, .556, .010), (s * .139, .66, .022), (s * .137, .78, .016), (s * .136, .895, -.018)], [.0125, .0125, .0118, .0112, .0100, .0080, .0012], STEEL, 'Metal', 12, curve=5)
    for x in (-.046, .046): m.tube([(x, .512, 0), (x * 1.02, .556, .009), (x * 1.03, .67, .022), (x * 1.03, .79, .016), (x * 1.03, .91, -.018)], [.0112, .0110, .0100, .0080, .0012], STEEL, 'Metal', 12, curve=5)

    m = Model('Rake', 'Tools', aodist=.12)
    m.tube([(0, -.78, 0), (0, -.76, 0), (0, .38, 0)], [.014, .0205, .0172], WOOD, 'Wood', 16, grain=1)
    for y in (-.70, -.62): m.tube([(0, y, 0), (0, y + .05, 0)], .0215, TEAL, 'Cloth', 16)
    m.lathe([(.0180, 0), (.0235, .004), (.0240, .03), (.021, .045), (.023, .09), (.034, .125), (.030, .135), (0, .135)], BEET, 'Glaze', (0, .35, 0)); m.ball(.0055, BRASS, 'Metal', (0, .372, .022))
    for i in range(11):
        a = math.radians((i - 5) * 8.6); sn, cs = math.sin(a), math.cos(a)
        m.tube([(sn * .03, .455 + cs * .012, 0), (sn * .12, .455 + cs * .12, .012), (sn * .24, .455 + cs * .24, .016), (sn * .315, .455 + cs * .315, .010), (sn * .333, .455 + cs * .333, .030), (sn * .330, .455 + cs * .330, .062)], [.0062, .0060, .0058, .0055, .0050, .0030], STEEL, 'Metal', 8, flat=.62, curve=3)
    for R_, q in ((.15, .0078), (.235, .006)): m.tube([(math.sin(math.radians(a)) * R_, .455 + math.cos(math.radians(a)) * R_, .016) for a in range(-45, 46, 6)], q, BEET, 'Glaze', 10)

    # Beet vacuum: barrel along +Z.
    m = Model('Vacuum', 'Tools', aodist=.2)
    m.box((.180, .165, .34), BEET, 'Plastic', (0, .012, -.05), bevel=.048, seg=4)
    m.box((.186, .050, .31), CREAM, 'Plastic', (0, -.070, -.05), bevel=.020, seg=3)
    m.box((.187, .012, .315), BRASS, 'Metal', (0, -.040, -.05), bevel=.004)
    for s in (-1, 1):
        m.cyl(.084, .034, CREAM, 'Plastic', (s * .092, .008, -.06), (0, 0, 90), bevel=.009)
        m.torus(.066, .009, BRASS, 'Metal', (s * .110, .008, -.06), (0, 0, 90), seg=40, rs=10)
        m.cyl(.060, .004, DARK, 'Rubber', (s * .1085, .008, -.06), (0, 0, 90))
        for k in range(7):
            a = k / 7 * math.tau
            m.box((.005, .046, .018), '7fd0c8', 'Metal', (s * .112, .008 + math.cos(a) * .030, -.06 + math.sin(a) * .030), (math.degrees(a), 0, s * 18), bevel=.002)
        m.ball(.013, BRASS, 'Metal', (s * .112, .008, -.06))
        for z in (-.18, .08): m.ball(.0065, BRASS, 'Metal', (s * .088, .060, z))
    m.lathe([(.070, 0), (.074, .010), (.070, .020), (.056, .045), (.052, .09)], STEELD, 'Metal', (0, .018, .108), (90, 0, 0))
    m.tube([(0, .018 - .004 * math.sin(i / 23 * math.pi), .195 + i * .0105) for i in range(24)], [.049 if i % 2 else .042 for i in range(24)], '34363f', 'Rubber', 20)
    m.lathe([(.045, 0), (.052, .006), (.054, .028), (.066, .052), (.084, .086), (.088, .096), (.085, .102), (.076, .098), (.054, .05), (.046, .0)], 'ee8430', 'Plastic', (0, .018, .435), (90, 0, 0))
    m.torus(.084, .0055, CREAM, 'Plastic', (0, .018, .532), (90, 0, 0), seg=40, rs=8)
    m.tube([(0, .075, .105), (0, .128, .096), (0, .152, .055), (0, .156, -.03), (0, .150, -.12), (0, .118, -.165), (0, .078, -.175)], [.015, .016, .0175, .018, .0175, .016, .015], DARK, 'Rubber', 16, curve=4)
    for z in (.05, .02, -.01, -.04, -.07, -.10): m.torus(.0185, .003, '4b4e5a', 'Rubber', (0, .1555, z), (90, 0, 0), seg=20, rs=6)
    m.box((.034, .014, .046), 'e0303a', 'Emit', (0, .100, -.208), (18, 0, 0), bevel=.005)
    m.lathe([(.066, 0), (.070, .008), (.066, .016), (.062, .050), (.048, .088), (.024, .108), (0, .113)], 'a8ded6', 'Glass', (0, .008, -.205), (-90, 0, 0)); m.torus(.067, .008, BRASS, 'Metal', (0, .008, -.214), (90, 0, 0), seg=36, rs=10)
    for x, y, z in ((.02, -.01, -.25), (-.022, .018, -.245), (.0, .03, -.262)): beets.bulb(m, 12, pos=(x, y, z), scale=(.15,) * 3, rot=(40, x * 4000, 0), mat='Paint', exact=True)

    # Beet launcher: revolver drum, barrel +Z.
    m = Model('Launcher', 'Tools', aodist=.2)
    m.lathe([(.056, 0), (.058, .01), (.052, .02), (.048, .30), (.052, .315), (.058, .33)], STEELD, 'Metal', (0, 0, .13), (90, 0, 0))
    for z in (.20, .29, .38): m.torus(.052, .0055, '6a717d', 'Metal', (0, 0, z), (90, 0, 0), seg=32, rs=8)
    m.lathe([(.056, 0), (.064, .006), (.066, .045), (.072, .06), (.080, .118), (.077, .126), (.064, .124), (.050, .10), (.046, .0)], 'ee8430', 'Plastic', (0, 0, .455), (90, 0, 0)); m.cyl(.048, .004, '101114', 'Rubber', (0, 0, .52), (90, 0, 0))
    m.torus(.0785, .0055, CREAM, 'Plastic', (0, 0, .578), (90, 0, 0), seg=40, rs=8)
    d = m.part('Drum', (0, -.015, 0))
    d.lathe([(0, 0), (.104, 0), (.114, .008), (.118, .02), (.118, .18), (.114, .192), (.104, .2), (0, .2)], '74b53c', 'Plastic', (0, -.015, -.1), (90, 0, 0))
    for i, (x, y) in enumerate(ring(6, .072)):
        d.cyl(.034, .203, '16171c', 'Rubber', (x, -.015 + y, 0), (90, 0, 0)); d.torus(.034, .0038, BRASS, 'Metal', (x, -.015 + y, .1005), (90, 0, 0), seg=24, rs=6); d.ball(.028, 'b02a62', 'Glaze', (x, -.015 + y, .092))
    for x, y in ring(6, .119, math.pi / 6): d.box((.018, .018, .14), '4d8a26', 'Plastic', (x * .985, -.015 + y * .985, 0), (0, 0, math.degrees(math.atan2(y, x))), bevel=.006)
    m.lathe([(0, 0), (.112, 0), (.123, .006), (.125, .034), (.116, .044), (0, .046)], STEELD, 'Metal', (0, -.015, -.152), (90, 0, 0)); m.lathe([(.118, 0), (.127, .005), (.127, .020), (.118, .026), (.05, .026), (.05, 0)], BRASS, 'Metal', (0, -.015, .104), (90, 0, 0))
    m.tube([(0, -.012, -.15), (0, -.020, -.22), (0, -.036, -.32), (0, -.058, -.42), (0, -.066, -.465)], [.046, .040, .046, .062, .060], WOOD, 'Wood', 20, curve=4, flat=1.25); m.tube([(0, -.066, -.462), (0, -.069, -.480)], [.063, .058], DARK, 'Rubber', 20, flat=1.25)
    m.tube([(0, -.105, -.095), (0, -.160, -.118), (0, -.225, -.150)], [.025, .023, .027], WOODD, 'Wood', 16, curve=4, flat=1.3); m.torus(.034, .0055, STEEL, 'Metal', (0, -.135, -.055), (0, 0, 90), seg=24, rs=8)
    m.tube([(0, .10, -.12), (0, .150, -.10), (0, .166, -.05), (0, .166, .12), (0, .150, .20), (0, .06, .25)], [.013, .014, .016, .016, .014, .012], WOOD, 'Wood', 14, curve=4)
    m.lathe([(.016, 0), (.020, .004), (.020, .055), (.016, .06), (0, .06)], DARK, 'Metal', (0, .200, -.02), (90, 0, 0)); m.ball(.013, '7fe0ff', 'Emit', (0, .200, .036), scale=(1, 1, .4)); m.beam((0, .17, .01), (0, .19, .01), .009, BRASS, 'Metal')

    m = Model('Grenade', 'Tools', aodist=.1)
    beets.bulb(m, 24, [(0, .09), (.05, .098), (.1, .078), (.136, .03), (.142, -.02), (.125, -.075), (.08, -.12), (0, -.14)], scale=(.7,) * 3, mat='Glaze')
    m.torus(.0985, .012, BRASS, 'Metal', (0, 0, 0), seg=36, rs=10); m.cyl(.026, .03, STEELD, 'Metal', (0, .078, 0), bevel=.005); m.ball(.018, 'ffcf3a', 'Emit', (0, .098, 0))
    for x, z in ring(4, .104): m.ball(.011, STEEL, 'Metal', (x, 0, z))

    # One smooth wing-shaped blade, thick in the middle and fine at the tips.
    m = Model('Boomerang', 'Tools', aodist=.1, angle=80)
    L = [(x, y, 0) for x, y in ((-.315, -.115), (-.27, -.065), (-.16, .035), (-.06, .112), (0, .13), (.06, .112), (.16, .035), (.27, -.065), (.315, -.115))]
    m.tube(L, [.020, .042, .050, .056, .060, .056, .050, .042, .020], WOOD, 'Wood', 16, flat=.42, curve=5, colorfn=lambda c, b: hexc(BEET) if abs(c.x) > .232 else hexc(CREAM) if abs(c.x) > .205 else hexc('f0b040') if abs(abs(c.x) - .07) < .008 else mixc(b, hexc('d9a05c'), .3 + .3 * math.sin(c.x * 60 + c.y * 40)))

    m = Model('Radio', 'Tools', aodist=.1)
    m.box((.130, .205, .050), '74b53c', 'Plastic', (0, 0, 0), bevel=.020, seg=4); m.box((.104, .170, .012), CREAM, 'Plastic', (0, 0, -.0235), bevel=.005, seg=2)
    m.lathe([(.034, 0), (.034, .008), (.030, .012), (0, .013)], 'f2b81e', 'Emit', (0, -.040, -.028), (-90, 0, 0)); m.torus(.035, .004, DARK, 'Metal', (0, -.040, -.030), (90, 0, 0), seg=32, rs=8)
    for k in range(4): m.box((.062, .0045, .005), '4a4e5a', 'Rubber', (0, .056 - k * .011, -.0295), bevel=.001)
    m.prism([(-.004, -.026), (.004, -.026), (.005, .026), (-.005, .026)], .004, DARK, 'Paint', (0, -.040, -.0425)); m.prism([(-.026, -.002), (.026, -.002), (.004, .010), (-.004, .010)], .004, DARK, 'Paint', (0, -.042, -.0425)); m.prism([(-.011, -.026), (.011, -.026), (0, -.017)], .004, DARK, 'Paint', (0, -.040, -.0425))
    m.tube([(.040, .095, 0), (.040, .125, 0)], .015, '4d8a26', 'Plastic', 16); m.tube([(.040, .12, 0), (.040, .275, 0)], [.0095, .0070], DARK, 'Rubber', 12); m.ball(.013, 'f2c230', 'Emit', (.040, .28, 0)); m.cyl(.013, .016, DARK, 'Rubber', (-.036, .107, 0), bevel=.003)
    for s in (-1, 1): m.box((.006, .08, .03), '4d8a26', 'Rubber', (s * .066, .0, 0), bevel=.003)

    m = Model('Beacon', 'Tools', aodist=.12)
    m.tube([(0, -.9, 0), (0, -.60, 0), (0, -.55, 0)], [.002, .015, .017], STEEL, 'Metal', 14); m.tube([(0, -.56, 0), (0, -.10, 0)], .021, DARK, 'Rubber', 18)
    for k in range(7): m.torus(.0215, .003, '4b4e5a', 'Rubber', (0, -.48 + k * .022, 0), seg=24, rs=6)
    m.lathe([(.021, 0), (.031, .006), (.031, .036), (.024, .044), (.024, .14), (.034, .150)], 'ee8430', 'Plastic', (0, -.12, 0))
    m.lathe([(.02, 0), (.060, .006), (.077, .026), (.079, .058), (.070, .070), (0, .070)], CREAM, 'Plastic', (0, .010, 0)); m.torus(.079, .006, 'ee8430', 'Plastic', (0, .052, 0), seg=40, rs=8)
    m.lathe([(.063, 0), (.068, .035), (.064, .075), (.044, .112), (.016, .128), (0, .13)], 'a8ded6', 'Glass', (0, .080, 0)); m.ball(.034, 'ffd23a', 'Emit', (0, .125, 0)); m.lathe([(.02, 0), (.010, .02), (.010, .05)], BRASS, 'Metal', (0, .08, 0))
    for x, z in ring(3, .075, .4): m.tube([(x, .08, z), (x * .98, .13, z * .98), (x * .62, .195, z * .62), (0, .215, 0)], .0042, BRASS, 'Metal', 8, curve=4)


def robots():
    """One chassis, three jobs. Faces +Z. Screen is its own part so the face can change."""
    def bot(name, c1, c2, trim):
        m = Model(name, 'Robots', aodist=.4)
        dark = '%02x%02x%02x' % tuple(int(v * 255 * .72) for v in hexc(c1))
        m.box((.565, .42, .47), c1, 'Plastic', (0, .50, 0), bevel=.085, seg=5)
        m.box((.612, .185, .515), CREAM, 'Plastic', (0, .775, 0), bevel=.070, seg=5)
        m.box((.618, .020, .520), trim, 'Plastic', (0, .690, 0), bevel=.009, seg=2)
        m.box((.480, .318, .030), '30333c', 'Rubber', (0, .60, .236), bevel=.014, seg=3)
        for a, b in (((-.222, .455), (.222, .455)), ((-.222, .745), (.222, .745)), ((-.222, .455), (-.222, .745)), ((.222, .455), (.222, .745))): m.beam((*a, .2515), (*b, .2515), .0085, '565b67', 'Metal')
        m.box((.52, .062, .085), c2, 'Plastic', (0, .375, .215), bevel=.026, seg=4)
        for s in (-1, 1): m.ball(.026, 'fff0b0', 'Emit', (s * .20, .376, .254), scale=(1, 1, .5)); m.torus(.027, .0052, STEEL, 'Metal', (s * .20, .376, .258), (90, 0, 0), seg=24, rs=6)
        m.box((.23, .014, .18), c2, 'Plastic', (0, .868, 0), bevel=.006, seg=2); m.lathe([(.050, 0), (.054, .006), (.050, .020), (.030, .032), (0, .035)], 'e0403a', 'Emit', (0, .872, 0))
        m.tube([(.21, .85, -.13), (.212, .88, -.131)], .013, STEELD, 'Metal', 12); m.tube([(.212, .87, -.131), (.215, .97, -.135), (.205, 1.07, -.15)], [.0055, .0045, .0038], STEELD, 'Metal', 8, curve=4); m.ball(.0165, 'e0403a', 'Emit', (.205, 1.08, -.15))
        for k in range(4): m.box((.22, .014, .010), dark, 'Rubber', (0, .56 - k * .030, -.2335), bevel=.003)      # back vents
        for s in (-1, 1):
            m.lathe([(0, 0), (.084, 0), (.092, .008), (.092, .030), (.078, .042), (.060, .046), (0, .046)], CREAM, 'Plastic', (s * .270, .58, 0), (0, 0, -90 * s)); m.cyl(.048, .05, STEELD, 'Metal', (s * .315, .58, 0), (0, 0, 90), bevel=.007)
            for y, z in ((.40, .15), (.40, -.15), (.655, -.15), (.655, .15)): m.ball(.0105, BRASS, 'Metal', (s * .281, y, z), scale=(.6, 1, 1))
        s = m.part('Screen', (0, .60, .252))
        s.poly([(-.2, .475, .2525), (.2, .475, .2525), (.2, .725, .2525), (-.2, .725, .2525)], [(0, 1, 2, 3)], '10251a', 'Screen', uvl=[(1, 0), (0, 0), (0, 1), (1, 1)], recalc=False, vary=0)
        for i, (sx, z) in enumerate(((-1, .145), (1, .145), (-1, -.145), (1, -.145))):
            w = m.part(f'Wheel{i}', (sx * .24, .14, z))
            w.lathe([(.085, -.052), (.112, -.052), (.127, -.044), (.132, -.028), (.132, .028), (.127, .044), (.112, .052), (.085, .052)], '2c2e36', 'Rubber', (sx * .245, .14, z), (0, 0, 90))
            for k in range(12):
                a = k / 12 * math.tau
                w.box((.102, .016, .030), '2c2e36', 'Rubber', (sx * .245, .14 + math.cos(a) * .134, z + math.sin(a) * .134), (math.degrees(a), 0, 0), bevel=.006, seg=2)
            w.lathe([(0, 0), (.030, 0), (.034, -.008), (.074, -.012), (.084, -.004), (.088, .010), (.088, .10)], c2, 'Plastic', (sx * (.245 + .058), .14, z), (0, 0, 90 * sx)); w.ball(.022, BRASS, 'Metal', (sx * .300, .14, z), scale=(.6, 1, 1))
            for k in range(5): a = k / 5 * math.tau; w.ball(.0075, STEEL, 'Metal', (sx * .2935, .14 + math.cos(a) * .052, z + math.sin(a) * .052))
        m.box((.35, .085, .40), STEELD, 'Metal', (0, .262, 0), bevel=.022, seg=2)
        for z in (.145, -.145): m.beam((-.24, .14, z), (.24, .14, z), .022, STEELD, 'Metal'); m.box((.10, .13, .05), STEELD, 'Metal', (0, .20, z), bevel=.012)
        for sx, nm in ((-1, 'ArmL'), (1, 'ArmR')):
            a = m.part(nm, (sx * .34, .58, 0))
            a.tube([(sx * .345, .58, 0), (sx * .395, .52, .02), (sx * .42, .46, .05)], [.034, .028, .028], STEEL, 'Metal', 16, curve=3); a.tube([(sx * .42, .46, .05), (sx * .41, .41, .12), (sx * .39, .36, .20)], [.028, .025, .028], STEEL, 'Metal', 16, curve=3)
            a.ball(.045, CREAM, 'Plastic', (sx * .42, .46, .05)); a.torus(.045, .006, trim, 'Plastic', (sx * .42, .46, .05), (0, 0, 90), seg=28, rs=8); a.ball(.041, CREAM, 'Plastic', (sx * .39, .36, .20))
            if name == 'RobotPlucker':
                for k in range(3):
                    t = k / 3 * math.tau + .5; dx, dy = math.cos(t), math.sin(t)
                    a.tube([(sx * .39 + dx * .018, .355 + dy * .018, .225), (sx * .39 + dx * .058, .345 + dy * .058, .285), (sx * .39 + dx * .046, .335 + dy * .046, .345), (sx * .39 + dx * .010, .33 + dy * .010, .385)], [.0165, .0170, .0140, .0060], c2, 'Plastic', 12, curve=4)
            elif name == 'RobotCollector':
                a.tube([(sx * .39 - .058, .335, .225), (sx * .39 - .052, .315, .30), (sx * .39 - .02, .306, .375), (sx * .39 + .02, .306, .375), (sx * .39 + .052, .315, .30), (sx * .39 + .058, .335, .225)], .013, c2, 'Plastic', 12, curve=4)
                a.box((.102, .012, .14), c2, 'Plastic', (sx * .39, .312, .30), (9, 0, 0), bevel=.005, seg=2); a.box((.118, .060, .022), c2, 'Plastic', (sx * .39, .350, .226), bevel=.009, seg=3)
            else:
                a.box((.062, .030, .27), c2, 'Plastic', (sx * .36, .338, .34), bevel=.013, seg=3); a.box((.070, .012, .10), '30333c', 'Rubber', (sx * .36, .356, .40), bevel=.005)
        p = m.part('Propeller', (0, .9, 0))
        p.tube([(0, .88, 0), (0, 1.0, 0)], [.024, .016], STEELD, 'Metal', 16); p.lathe([(.034, 0), (.038, .010), (.032, .034), (.014, .052), (0, .055)], BRASS, 'Metal', (0, .995, 0))
        for k in (-1, 1):
            p.tube([(k * .02, 1.018, 0), (k * .10, 1.020, 0), (k * .26, 1.022, 0), (k * .385, 1.022, 0), (k * .41, 1.022, 0)], [.018, .036, .050, .044, .012], 'ee8430', 'Plastic', 14, flat=.16, curve=3, colorfn=lambda c, b: hexc(CREAM) if abs(c.x) > .33 else b)
        return m
    m = bot('RobotPlucker', 'e06a2c', '8a3018', 'ffd27a')
    m = bot('RobotCollector', '2f7db4', 'e8b040', 'e8b040')
    m.box((.47, .34, .06), '2f7db4', 'Plastic', (0, .46, -.43), bevel=.024, seg=3); m.box((.47, .045, .24), STEELD, 'Metal', (0, .30, -.34), bevel=.012)
    for s in (-1, 1): m.box((.045, .30, .22), '2f7db4', 'Plastic', (s * .214, .45, -.33), bevel=.018, seg=3)
    m.box((.49, .030, .075), 'e8b040', 'Plastic', (0, .635, -.43), bevel=.012, seg=2)
    m = bot('RobotHauler', '78a83e', 'f3e6c9', 'f3e6c9')
    for i in range(4): m.plank((.52, .030, .082), WOOD, (0, .30, -.270 - i * .088), bevel=.008)
    for s in (-1, 1): m.beam((s * .2, .272, -.23), (s * .2, .272, -.58), .015, STEELD, 'Metal')
    m.tube([(-.2, .30, -.24), (-.2, .92, -.262), (-.17, 1.0, -.265), (.17, 1.0, -.265), (.2, .92, -.262), (.2, .30, -.24)], .0165, STEEL, 'Metal', 14, curve=4); m.tube([(-.15, 1.0, -.265), (.15, 1.0, -.265)], .0235, 'ee8430', 'Rubber', 16)
    for y in (.5, .72): m.beam((-.2, y, -.25), (.2, y, -.25), .011, STEEL, 'Metal')

    m = Model('Drone', 'Robots', aodist=.15)
    m.box((.25, .125, .25), BEET, 'Plastic', (0, 0, 0), bevel=.055, seg=5); m.box((.256, .014, .256), BRASS, 'Metal', (0, -.018, 0), bevel=.006); m.ball(.046, '7fe0ff', 'Emit', (0, -.004, .112), scale=(1, 1, .6)); m.torus(.047, .008, DARK, 'Metal', (0, -.004, .120), (90, 0, 0), seg=32, rs=8)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube([(sx * .08, .03, sz * .08), (sx * .15, .060, sz * .15), (sx * .22, .060, sz * .22)], [.017, .013, .013], STEELD, 'Metal', 12, curve=3); m.cyl(.11, .004, 'd6e4ec', 'Glass', (sx * .22, .105, sz * .22)); m.torus(.115, .007, CREAM, 'Plastic', (sx * .22, .098, sz * .22), seg=36, rs=8); m.lathe([(.020, 0), (.022, .035), (.012, .052), (0, .054)], DARK, 'Metal', (sx * .22, .050, sz * .22))
            m.beam((sx * .22 - .11, .098, sz * .22), (sx * .22 + .11, .098, sz * .22), .004, CREAM, 'Plastic')
    m.lathe([(.05, 0), (.050, -.04), (.058, -.07), (.082, -.11), (.078, -.11), (.05, -.06)], DARK, 'Rubber', (0, -.055, 0))

    m = Model('Plane', 'Robots', aodist=1)
    m.lathe([(0, 2.62), (.20, 2.58), (.40, 2.40), (.54, 1.95), (.61, 1.2), (.61, .4), (.55, -.5), (.42, -1.5), (.26, -2.4), (.12, -2.95), (0, -3.05)], BEET, 'Glaze', (0, 0, 0), (90, 0, 0)); m.lathe([(.545, 1.93), (.575, 1.95), (.585, 2.05), (.50, 2.20), (.46, 2.22)], CREAM, 'Plastic', (0, 0, 0), (90, 0, 0))
    def wing(w, c, y, z, b):
        m.tube([(-w, y, z), (-w + .10, y, z), (-w * .6, y, z), (w * .6, y, z), (w - .10, y, z), (w, y, z)], [c * .28, c * .44, c * .5, c * .5, c * .44, c * .28], b, 'Plastic', 20, flat=.11, curve=2, colorfn=lambda q, k: hexc(BEET) if abs(q.x) > w * .78 else k)
    wing(3.9, 1.25, .66, .7, CREAM); wing(3.6, 1.15, -.42, .6, CREAM)
    for s in (-1, 1):
        for x in (1.35, 2.85): m.tube([(s * x, -.40, .85), (s * x, .64, .95)], .034, WOOD, 'Wood', 12); m.tube([(s * x, -.40, .32), (s * x, .64, .42)], .034, WOOD, 'Wood', 12)
        for q in (1, -1): m.tube([(s * 1.35, -.4 * q, .6), (s * 2.85, .64 * q if q > 0 else .4, .65)], .009, STEEL, 'Metal', 8)
        m.tube([(s * .3, .45, .7), (s * .42, .64, .7)], .04, WOOD, 'Wood', 12); m.lathe([(0, -.08), (.13, -.08), (.16, -.06), (.24, -.07), (.30, -.05), (.315, 0), (.30, .05), (.24, .07), (.16, .06), (.13, .08), (0, .08)], DARK, 'Rubber', (s * .72, -1.15, 1.0), (0, 0, 90), colorfn=lambda q, b: hexc(CREAM) if math.hypot(q.x, q.z) < .17 else b)
        m.tube([(s * .38, -.35, 1.15), (s * .66, -1.12, 1.0)], .036, STEELD, 'Metal', 12); m.tube([(s * .38, -.35, .75), (s * .66, -1.12, 1.0)], .030, STEELD, 'Metal', 12)
    m.tube([(-1.3, .1, -2.6), (-1.1, .1, -2.6), (1.1, .1, -2.6), (1.3, .1, -2.6)], [.18, .34, .36, .2], CREAM, 'Plastic', 18, flat=.12, curve=3); m.prism([(-.42, 0), (.45, 0), (.36, .60), (.22, .92), (0, 1.02), (-.2, .96), (-.32, .6)], .075, CREAM, 'Plastic', (0, .1, -2.65), (0, 90, 0), bevel=.022); beets.bulb(m, 14, pos=(.045, .55, -2.62), rot=(0, 90, 0), scale=(1.5, 1.4, .12), mat='Paint', exact=True)
    m.lathe([(.34, 0), (.36, .04), (.31, .05), (.29, .20), (.18, .34), (0, .38)], 'a8ded6', 'Glass', (0, .50, -.30), scale=(1, 1, 1.4)); m.ball(.20, 'b02a62', 'Paint', (0, .66, -.36)); m.torus(.36, .035, WOODD, 'Cloth', (0, .52, -.30), seg=36, rs=8, scale=(1, 1, 1.4))
    for k in range(7): a = k / 7 * math.tau; m.lathe([(.06, 0), (.07, .02), (.07, .12), (.05, .14)], STEELD, 'Metal', (math.cos(a) * .42, math.sin(a) * .42, 2.16), (0, 0, math.degrees(a) - 90))
    p = m.part('Prop', (0, 0, 2.6)); p.lathe([(.15, 0), (.16, .03), (.11, .16), (0, .22)], BRASS, 'Metal', (0, 0, 2.58), (90, 0, 0))
    for k in (-1, 1): p.tube([(0, k * .06, 2.64), (0, k * .3, 2.64), (.0, k * .75, 2.64), (0, k * 1.05, 2.64)], [.07, .105, .115, .04], WOODD, 'Wood', 14, flat=.26, curve=4, colorfn=lambda q, b: hexc('f2b81e') if abs(q.y) > .86 else b)


if __name__ == '__main__':
    reset(); tools(); robots()
    finish_all(os.path.join(ROOT, 'blender', 'tools.blend'), sys.argv[-1] if sys.argv[-1].endswith('.png') else None)
