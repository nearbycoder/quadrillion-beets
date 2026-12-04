"""Small modelling toolkit used by every Beets asset script.

Everything is authored in *Unity space* (x right, y up, z forward, metres) and
converted to Blender space on finish, so what a script says is what Unity shows.

Each part gets: a colour, a material slot, optional bevel (bevel faces are
lightened for a hand-painted worn edge), and grain-aligned UVs (1 uv = 1 m).
On finish(), ambient occlusion is ray-cast into vertex-colour alpha.
"""
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix, Euler, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS = os.path.join(ROOT, "game", "Assets", "Models")

U2B = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def mixc(a, b, t):
    return tuple(a[i] * (1 - t) + b[i] * t for i in range(3))


def col(c):
    return hexc(c) if isinstance(c, str) else c


_mats = {}


def fine(r):
    """How many sides a round shape of this radius needs to look round up close."""
    return 8 if r < .008 else 12 if r < .02 else 16 if r < .05 else 24 if r < .15 else 32 if r < .8 else 40


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    attr = nt.nodes.new('ShaderNodeVertexColor')
    attr.layer_name = 'Col'
    mul = nt.nodes.new('ShaderNodeVectorMath')
    mul.operation = 'SCALE'
    nt.links.new(attr.outputs['Color'], mul.inputs[0])
    nt.links.new(attr.outputs['Alpha'], mul.inputs['Scale'])
    nt.links.new(mul.outputs[0], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.35 if name == 'Metal' else 0.8
    if name == 'Emit':
        nt.links.new(attr.outputs['Color'], bsdf.inputs['Emission Color'])
        bsdf.inputs['Emission Strength'].default_value = 1.5
    return m


def spline(pts, rs, k):
    """Catmull-Rom through the points, with the radii carried along."""
    P = [Vector(p) for p in pts]
    P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]
    out, ro = [], []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for j in range(k):
            t = j / k
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
            s = t * t * (3 - 2 * t)
            ro.append(rs[i - 1] * (1 - s) + rs[i] * s)
    return out + [P[-2]], ro + [rs[-1]]


class Part:
    """One node of the exported hierarchy (robots, gates, chests have several)."""

    def __init__(self, name, pivot=(0, 0, 0), parent=None):
        self.name, self.pivot, self.parent = name, Vector(pivot), parent
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.color.new('Col')
        self.fcol = self.bm.loops.layers.float_color.new('ColF') if False else None
        self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.mats = []
        self.rng = random.Random(sum(map(ord, name)))
        self.normals = None

    # -- plumbing -----------------------------------------------------------
    def _mat(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def add(self, src, color, mat='Paint', rot=(0, 0, 0), pos=(0, 0, 0), scale=(1, 1, 1), smooth=True,
            vary=0.05, grain=None, uvs=1.0, light=None, colorfn=None, matrix=None, keepuv=False, wear=1.22):
        """Merge a temp bmesh (local space) into this part."""
        color = col(color)
        k = 1 + self.rng.uniform(-vary, vary)
        base = tuple(min(1, c * k) for c in color)
        M = matrix if matrix is not None else (Matrix.Translation(Vector(pos)) @
             Euler([math.radians(a) for a in rot], 'YXZ').to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1)))
        src.normal_update()
        mi = self._mat(mat)
        if grain is None and src.verts:
            ext = [max(v.co[i] for v in src.verts) - min(v.co[i] for v in src.verts) for i in range(3)]
            grain = ext.index(max(ext))
        off = (self.rng.random() * 4, self.rng.random() * 4)
        light = light or set()
        vm = {}
        for v in src.verts:
            vm[v] = self.bm.verts.new(M @ v.co)
        flip = M.to_3x3().determinant() < 0
        srcuv = src.loops.layers.uv.active if keepuv else None
        for f in src.faces:
            vs = [vm[v] for v in f.verts]
            if flip:
                vs = vs[::-1]
            try:
                nf = self.bm.faces.new(vs)
            except ValueError:
                continue
            nf.material_index = mi
            nf.smooth = smooth
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            others = [i for i in range(3) if i != ax]
            if grain in others:
                ui, vi = grain, [i for i in others if i != grain][0]
            else:
                ui, vi = others
            ls = list(f.loops)
            if flip:
                ls = ls[::-1]
            fc = tuple(min(1, c * wear + (wear - 1) * .14) for c in base) if f in light else base
            for nl, l in zip(nf.loops, ls):
                c = l.vert.co
                nl[self.uv].uv = l[srcuv].uv if srcuv else (c[ui] * uvs + off[0], c[vi] * uvs + off[1])
                cc = colorfn(c, fc) if colorfn else fc
                nl[self.col] = (*cc, 1)
        src.free()
        return self

    # -- primitives ---------------------------------------------------------
    def box(self, size, color, mat='Wood', pos=(0, 0, 0), rot=(0, 0, 0), bevel=0.012, seg=1, taper=None, jit=0, sub=0, **kw):
        b = bmesh.new()
        bmesh.ops.create_cube(b, size=1)
        for v in b.verts:
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
            if taper and v.co.y > 0:
                v.co.x *= taper[0] if isinstance(taper, tuple) else taper
                v.co.z *= taper[1] if isinstance(taper, tuple) else taper
        if sub:
            bmesh.ops.subdivide_edges(b, edges=b.edges[:], cuts=sub, use_grid_fill=True)
        if jit:
            for v in b.verts:
                v.co += Vector([self.rng.uniform(-jit, jit) for _ in range(3)])
        light = set()
        if bevel:
            bv = min(bevel, min(size) * 0.45)
            es = [e for e in b.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.6]
            r = bmesh.ops.bevel(b, geom=es, offset=bv, segments=seg, profile=0.5, affect='EDGES')
            light = set(r['faces'])
        return self.add(b, color, mat, rot, pos, light=light, smooth=kw.pop('smooth', False), **kw)

    def cyl(self, r, h, color, mat='Metal', pos=(0, 0, 0), rot=(0, 0, 0), r2=None, seg=24, bevel=0.0, smooth=True, caps=True, **kw):
        """Cylinder along Y, centred on pos. Eight sides or fewer stays a crisp polygon."""
        poly = seg <= 8 and bevel > 0
        if seg > 8: seg = max(seg, fine(max(r, r2 or 0)))
        b = bmesh.new()
        bmesh.ops.create_cone(b, cap_ends=caps, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
        bmesh.ops.rotate(b, verts=b.verts, matrix=Matrix.Rotation(-math.pi / 2, 3, 'X'))
        light = set()
        if bevel:
            es = [e for e in b.edges if len(e.link_faces) == 2 and (poly or any(len(f.verts) > 4 for f in e.link_faces))]
            light = set(bmesh.ops.bevel(b, geom=es, offset=bevel, segments=1 if poly else 2, profile=0.5, affect='EDGES')['faces'])
        return self.add(b, color, mat, rot, pos, light=light, smooth=smooth, **kw)

    def beam(self, a, b_, r, color, mat='Wood', r2=None, seg=8, square=False, **kw):
        """Cylinder or square beam from a to b."""
        a, b_ = Vector(a), Vector(b_)
        d = b_ - a
        L = d.length
        q = Vector((0, 1, 0)).rotation_difference(d).to_matrix().to_4x4()
        M = Matrix.Translation((a + b_) / 2) @ q
        if square:
            return self.box((r * 2, L, r * 2), color, mat, matrix=M, **kw)
        return self.cyl(r, L, color, mat, r2=r2, seg=seg, matrix=M, **kw)

    def lathe(self, prof, color, mat='Paint', pos=(0, 0, 0), rot=(0, 0, 0), seg=20, colorfn=None, scale=(1, 1, 1), smooth=True, **kw):
        """Revolve [(radius, y), ...] around Y. smooth=False keeps it a crisp polygon."""
        exact = kw.pop('exact', False)
        k = kw.pop('curve', 0)
        if k:
            q, _r = spline([(r, y, 0) for r, y in prof], [0] * len(prof), k)
            prof = [(max(0, v.x), v.y) for v in q]
        if smooth and seg > 8 and not exact: seg = max(seg, fine(max(r for r, _ in prof)))
        b = bmesh.new()
        rings = []
        for r, y in prof:
            if r < 1e-5:
                rings.append([b.verts.new((0, y, 0))])
            else:
                rings.append([b.verts.new((r * math.cos(2 * math.pi * i / seg), y, r * math.sin(2 * math.pi * i / seg))) for i in range(seg)])
        for A, B in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg
                vs = ([A[0]] if len(A) == 1 else [A[i], A[j]]) + ([B[0]] if len(B) == 1 else [B[j], B[i]])
                if len(vs) >= 3:
                    b.faces.new(vs)
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        return self.add(b, color, mat, rot, pos, scale, colorfn=colorfn, smooth=smooth, **kw)

    def ball(self, r, color, mat='Paint', pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), sub=2, **kw):
        sub = max(sub, 2 if r * max(scale) < .03 else 3)
        b = bmesh.new()
        bmesh.ops.create_icosphere(b, subdivisions=sub, radius=r)
        return self.add(b, color, mat, rot, pos, scale, **kw)

    def torus(self, R, r, color, mat='Metal', pos=(0, 0, 0), rot=(0, 0, 0), seg=20, rs=8, arc=1.0, scale=(1, 1, 1), **kw):
        pts = [Vector((R * math.cos(2 * math.pi * arc * i / seg), 0, R * math.sin(2 * math.pi * arc * i / seg))) for i in range(seg + (0 if arc == 1 else 1))]
        return self.tube(pts, r, color, mat, pos=pos, rot=rot, seg=rs, closed=arc == 1, scale=scale, **kw)

    def tube(self, pts, r, color, mat='Paint', seg=8, closed=False, caps=True, pos=(0, 0, 0), rot=(0, 0, 0), flat=1.0, **kw):
        """Swept tube through points; r is a number or list. flat squashes the section. curve adds points between."""
        pts = [Vector(p) for p in pts]
        rs = list(r) if isinstance(r, (list, tuple)) else [r] * len(pts)
        k = kw.pop('curve', 0)
        if k: pts, rs = spline(pts, rs, k)
        if not kw.pop('exact', False): seg = max(seg, min(16, fine(max(rs))))
        n = len(pts)
        b = bmesh.new()
        rings, up = [], None
        for i, p in enumerate(pts):
            if closed:
                t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
            else:
                t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            if up is None:
                up = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
            side = t.cross(up).normalized()
            up = side.cross(t).normalized()
            rings.append([b.verts.new(p + (side * math.cos(2 * math.pi * k / seg) + up * math.sin(2 * math.pi * k / seg) * flat) * rs[i]) for k in range(seg)])
        for i in range(n if closed else n - 1):
            A, B = rings[i], rings[(i + 1) % n]
            for k in range(seg):
                b.faces.new((A[k], A[(k + 1) % seg], B[(k + 1) % seg], B[k]))
        if not closed and caps:
            b.faces.new(rings[0][::-1])
            b.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        return self.add(b, color, mat, rot, pos, kw.pop('scale', (1, 1, 1)), **kw)

    def poly(self, verts, faces, color, mat='Paint', pos=(0, 0, 0), rot=(0, 0, 0), recalc=True, uvs=1.0, uvl=None, **kw):
        b = bmesh.new()
        vs = [b.verts.new(v) for v in verts]
        lay = b.loops.layers.uv.new('u') if uvl else None
        for f in faces:
            bf = b.faces.new([vs[i] for i in f])
            if uvl:
                for l, i in zip(bf.loops, f):
                    l[lay].uv = uvl[i]
        if recalc:
            bmesh.ops.recalc_face_normals(b, faces=b.faces)
        return self.add(b, color, mat, rot, pos, kw.pop('scale', (1, 1, 1)), uvs=uvs, keepuv=bool(uvl), **kw)

    def prism(self, outline, depth, color, mat='Paint', pos=(0, 0, 0), rot=(0, 0, 0), bevel=0.0, **kw):
        """Extrude an XY outline along Z, centred."""
        b = bmesh.new()
        f = b.faces.new([b.verts.new((x, y, -depth / 2)) for x, y in outline])
        ex = bmesh.ops.extrude_face_region(b, geom=[f])
        bmesh.ops.translate(b, verts=[v for v in ex['geom'] if isinstance(v, bmesh.types.BMVert)], vec=(0, 0, depth))
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        light = set()
        if bevel:
            es = [e for e in b.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.5]
            light = set(bmesh.ops.bevel(b, geom=es, offset=bevel, segments=1, profile=0.5, affect='EDGES')['faces'])
        return self.add(b, color, mat, rot, pos, light=light, smooth=kw.pop('smooth', False), **kw)

    def text(self, txt, size, color, pos=(0, 0, 0), rot=(0, 0, 0), depth=.01, mat='Paint', font='Fredoka-SemiBold.ttf'):
        """Raised lettering, centred, readable from -Z (rotate 180 about Y to face +Z)."""
        cu = bpy.data.curves.new('t', 'FONT')
        cu.body, cu.size, cu.align_x, cu.align_y, cu.extrude, cu.resolution_u = txt, size, 'CENTER', 'CENTER', depth / 2, 2
        fp = os.path.join(ROOT, 'game', 'Assets', 'Fonts', font)
        cu.font = bpy.data.fonts.load(fp, check_existing=True)
        ob = bpy.data.objects.new('t', cu)
        bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.update()
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        b = bmesh.new()
        b.from_mesh(me)
        bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5)
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        bpy.data.objects.remove(ob)
        return self.add(b, color, mat, rot, pos, smooth=False, vary=0)

    def rock(self, size, color='8f9094', pos=(0, 0, 0), rot=(0, 0, 0), cuts=16, seed=0, boxy=.55, sub=3, bevel=.05, mat='Rock', dissolve=11, keep=.74, **kw):
        """Chiselled rock: a blob repeatedly sheared flat by random planes, edges worn."""
        r = random.Random(seed * 7919 + 13)
        b = bmesh.new()
        bmesh.ops.create_icosphere(b, subdivisions=sub, radius=1)
        for v in b.verts:
            m_ = max(abs(v.co.x), abs(v.co.y), abs(v.co.z))
            v.co = v.co.lerp(v.co / m_, boxy)
            v.co *= 1 + .16 * noise.noise(v.co * 1.3 + Vector((seed * 3.1, 0, 0)))
        for _ in range(cuts):
            n = Vector((r.gauss(0, 1), r.gauss(0, .55), r.gauss(0, 1))).normalized()
            ext = max(v.co.dot(n) for v in b.verts)
            d = ext * r.uniform(keep, .97)
            for v in b.verts:
                k = v.co.dot(n) - d
                if k > 0:
                    v.co -= n * k
        for v in b.verts:
            v.co = Vector((v.co.x * size[0] / 2, v.co.y * size[1] / 2, v.co.z * size[2] / 2))
        hull = bmesh.ops.convex_hull(b, input=b.verts[:], use_existing_faces=False)
        bmesh.ops.delete(b, geom=list({g for g in hull['geom_interior'] + hull['geom_unused'] if isinstance(g, bmesh.types.BMVert)}), context='VERTS')
        loose = [f for f in b.faces if f not in set(g for g in hull['geom'] if isinstance(g, bmesh.types.BMFace))]
        if loose: bmesh.ops.delete(b, geom=loose, context='FACES_ONLY')
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        bmesh.ops.dissolve_limit(b, angle_limit=math.radians(dissolve), verts=b.verts, edges=b.edges)
        bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4])
        light = set()
        if bevel:
            b.normal_update()
            es = [e for e in b.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(22)]
            light = set(bmesh.ops.bevel(b, geom=es, offset=bevel, segments=1, profile=.5, affect='EDGES', clamp_overlap=True)['faces'])
        return self.add(b, color, mat, rot, pos, light=light, smooth=kw.pop('smooth', False), wear=1.09, **kw)

    def cards(self, blobs, count, size, color, color2, mat='Leaves', seed=0, flat=.35):
        """Leaf cards scattered over blobs [(centre, radius)], shaded as if each blob were a sphere."""
        r = random.Random(seed)
        tot = sum(R ** 2 for _, R in blobs)
        c1, c2 = col(color), col(color2)
        lo = min(c[1] - R for c, R in blobs)
        hi = max(c[1] + R for c, R in blobs)
        for c, R in blobs:
            c = Vector(c)
            n = int(count * R * R / tot)
            for i in range(n):
                z = 1 - (2 * i + 1) / n
                a = i * 2.39996 + r.uniform(-.3, .3)
                s = math.sqrt(1 - z * z)
                d = Vector((s * math.cos(a), z, s * math.sin(a)))
                p = c + d * R * r.uniform(.72, 1.0)
                if d.y < -.55 and r.random() < .6:
                    continue
                nrm = (d + Vector([r.uniform(-1, 1) for _ in range(3)]) * .55).normalized()
                t = nrm.cross(Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))).normalized()
                u = nrm.cross(t)
                h = size * r.uniform(.75, 1.2) / 2
                vs = [p + t * x * h + u * y * h for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
                k = max(0, min(1, (p.y - lo) / (hi - lo) + r.uniform(-.2, .2)))
                self.poly(vs, [(0, 1, 2, 3)], mixc(c1, c2, k), mat, uvl=[(0, 0), (1, 0), (1, 1), (0, 1)], recalc=False, vary=.05)
        bl = [((U2B @ Vector(c).to_4d()).to_3d(), R) for c, R in blobs]
        piv = (U2B @ self.pivot.to_4d()).to_3d()

        def setn(me):
            leaf = {i for i, m_ in enumerate(self.mats) if m_ == mat}
            out = [None] * len(me.loops)
            for p_ in me.polygons:
                ctr = p_.center + piv
                cb = min(bl, key=lambda q: (ctr - q[0]).length / q[1])
                for li in p_.loop_indices:
                    if p_.material_index in leaf:
                        v = me.vertices[me.loops[li].vertex_index].co + piv
                        nn = (v - cb[0]).normalized()
                        nn.z += flat
                        out[li] = nn.normalized()
                    else:
                        out[li] = (me.corner_normals[li].vector if p_.use_smooth else p_.normal).copy()
            me.normals_split_custom_set(out)
        self.normals = setn

    def blend(self, shapes, color, mat='Paint', voxel=.006, smooth=4, tris=900, colorfn=None, **kw):
        """Melt shapes into one smooth skin. shapes: ('ball', pos, r[, scale]) or ('limb', points, radii)."""
        t = Part('t')
        for sh in shapes:
            if sh[0] == 'ball':
                t.ball(sh[2], color, pos=sh[1], scale=sh[3] if len(sh) > 3 else (1, 1, 1), sub=3)
            else:
                pts, rs = spline(sh[1], sh[2], 5)
                t.tube(pts, rs, color, seg=14)
                for q, r in ((pts[0], rs[0]), (pts[-1], rs[-1])): t.ball(r, color, pos=q, sub=3)
        me = bpy.data.meshes.new('b')
        t.bm.to_mesh(me)
        ob = bpy.data.objects.new('b', me)
        bpy.context.scene.collection.objects.link(ob)
        m = ob.modifiers.new('r', 'REMESH'); m.mode, m.voxel_size = 'VOXEL', voxel
        m = ob.modifiers.new('s', 'SMOOTH'); m.factor, m.iterations = .5, smooth
        bpy.context.view_layer.update()
        n = len(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons) * 2
        m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / max(1, n))
        bpy.context.view_layer.update()
        ev = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        b = bmesh.new()
        b.from_mesh(ev)
        bpy.data.objects.remove(ob)
        return self.add(b, color, mat, colorfn=colorfn, vary=0, **kw)

    def plank(self, size, color, pos=(0, 0, 0), rot=(0, 0, 0), **kw):
        kw.setdefault('vary', 0.14)
        kw.setdefault('bevel', 0.012)
        return self.box(size, color, 'Wood', pos, rot, **kw)


def weighted(me, bm, angle):
    """Normals that lean towards the big faces, so a thin bevel reads as a soft rounded edge."""
    lim = math.cos(math.radians(angle))
    bm.normal_update()
    area = {f: f.calc_area() for f in bm.faces}
    out = []
    for f in bm.faces:
        n0 = f.normal
        for l in f.loops:
            acc = Vector()
            for g in l.vert.link_faces:
                if g.normal.dot(n0) > lim: acc += g.normal * area[g]
            out.append(acc.normalized() if acc.length > 1e-12 else n0.copy())
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.normals_split_custom_set(out)


class Model:
    """A named asset: one or more Parts, exported to one FBX."""
    all = []

    def __init__(self, name, folder='Props', ao=0.75, aodist=1.0, angle=60):
        self.name, self.folder, self.ao, self.aodist, self.angle = name, folder, ao, aodist, angle
        self.parts = [Part(name)]
        Model.all.append(self)

    def __getattr__(self, k):
        return getattr(self.parts[0], k)

    def part(self, name, pivot=(0, 0, 0), parent=None):
        p = Part(name, pivot, parent or self.parts[0])
        self.parts.append(p)
        return p

    def _bake_ao(self):
        tris, vs, base = [], [], 0
        for p in self.parts:
            p.bm.normal_update()
            p.bm.verts.index_update()
            vs += [v.co + p.pivot if False else v.co.copy() for v in p.bm.verts]
            for f in p.bm.faces:
                idx = [v.index + base for v in f.verts]
                tris += [(idx[0], idx[i], idx[i + 1]) for i in range(1, len(idx) - 1)]
            base += len(p.bm.verts)
        if not tris:
            return
        tree = BVHTree.FromPolygons(vs, tris)
        rng = random.Random(7)
        dirs = []
        N = 40
        for i in range(N):
            z = 1 - (2 * i + 1) / N
            a = i * 2.399963
            s = math.sqrt(1 - z * z)
            dirs.append(Vector((s * math.cos(a), z, s * math.sin(a))))
        for p in self.parts:
            cache = {}
            for f in p.bm.faces:
                for l in f.loops:
                    n = (l.vert.normal if f.smooth else f.normal)
                    key = (l.vert.index, round(n.x, 1), round(n.y, 1), round(n.z, 1))
                    if key not in cache:
                        o = l.vert.co * 1.0 + n * 0.004 + (f.calc_center_median() - l.vert.co) * 0.04
                        hit = tot = 0
                        for d in dirs:
                            w = d.dot(n)
                            if w <= 0.05:
                                continue
                            tot += w
                            r = tree.ray_cast(o, d, self.aodist)
                            if r[0] is not None:
                                hit += w * (1 - r[3] / self.aodist * 0.6)
                        cache[key] = 1 - self.ao * min(1, hit / max(tot, 1e-4))
                    c = l[p.col]
                    l[p.col] = (c[0], c[1], c[2], cache[key])

    def finish(self, export=True):
        if self.ao > 0:
            self._bake_ao()
        if getattr(self, 'alphafn', None):
            for p in self.parts:
                for f in p.bm.faces:
                    for l in f.loops:
                        c = l[p.col]
                        l[p.col] = (c[0], c[1], c[2], self.alphafn(l.vert.co))
        objs, omap = [], {}
        for p in self.parts:
            me = bpy.data.meshes.new(p.name)
            piv = Matrix.Translation(-p.pivot)
            if len(self.parts) == 1 or p.pivot.length >= 0:
                p.bm.transform(U2B @ piv)
            bmesh.ops.reverse_faces(p.bm, faces=p.bm.faces[:])
            p.bm.to_mesh(me)
            if p.normals is not None:
                p.normals(me)
            else:
                weighted(me, p.bm, self.angle)
            me.color_attributes.active_color_index = 0
            me.color_attributes.render_color_index = 0
            for m in p.mats:
                me.materials.append(material(m))
            ob = bpy.data.objects.new(p.name, me)
            bpy.context.scene.collection.objects.link(ob)
            omap[p] = ob
            objs.append(ob)
        for p in self.parts:
            ob = omap[p]
            if p.parent:
                ob.parent = omap[p.parent]
                ob.location = (U2B @ (p.pivot - p.parent.pivot).to_4d()).to_3d()
            else:
                ob.location = (0, 0, 0)
        self.objs = objs
        if export:
            d = os.path.join(MODELS, self.folder)
            os.makedirs(d, exist_ok=True)
            bpy.ops.object.select_all(action='DESELECT')
            for o in objs:
                o.select_set(True)
            bpy.context.view_layer.objects.active = objs[0]
            bpy.ops.export_scene.fbx(filepath=os.path.join(d, self.name + '.fbx'), use_selection=True,
                                     apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                     bake_space_transform=True, object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=False,
                                     mesh_smooth_type='OFF', colors_type='SRGB', add_leaf_bones=False, bake_anim=False)
        tris = sum(len(f.verts) - 2 for p in self.parts for f in p.bm.faces)
        for p in self.parts:
            p.bm.free()
        print(f"MODEL {self.folder}/{self.name} tris={tris} parts={len(objs)}", flush=True)
        return objs


def finish_all(blend=None, sheet=None, spacing=None):
    """Export everything, lay it out in a grid, save a .blend and a preview sheet."""
    models = Model.all[:]
    for m in models:
        m.finish()
    bpy.context.view_layer.update()
    cols = max(1, math.ceil(math.sqrt(len(models) * 1.6)))
    cell = []
    for m in models:
        mn, mx = Vector((1e9,) * 3), Vector((-1e9,) * 3)
        for o in m.objs:
            for c in o.bound_box:
                w = o.matrix_world @ Vector(c)
                mn = Vector(map(min, mn, w))
                mx = Vector(map(max, mx, w))
        cell.append((mn, mx))
    S = 2.0
    for i, m in enumerate(models):
        mn, mx = cell[i]
        size = max((mx - mn).length, 1e-3)
        k = S * 0.9 / size
        e = bpy.data.objects.new('_' + m.name, None)
        bpy.context.scene.collection.objects.link(e)
        c = (mn + mx) / 2
        e.scale = (k, k, k)
        e.rotation_euler = (0, 0, math.radians(-28))
        r = Matrix.Rotation(math.radians(-28), 3, 'Z')
        e.location = Vector(((i % cols) * S * 0.92, 0, -(i // cols) * S * 0.92)) - (r @ c) * k
        m.objs[0].parent = e
    if blend:
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    if sheet:
        render_sheet(sheet, cols, math.ceil(len(models) / cols), S * 0.92)
    Model.all.clear()


def render_sheet(path, cols, rows, S):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(cols, rows * cols / cols) * S
    cx, cz = (cols - 1) * S / 2, -(rows - 1) * S / 2
    t = math.radians(18)
    cam.location = (cx, -60 * math.cos(t), cz + 60 * math.sin(t))
    cam.rotation_euler = (math.radians(90) - t, 0, 0)
    for rot, e in (((50, 0, 35), 3.5), ((60, 0, -120), 1.0)):
        s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
        s.data.energy = e
        s.rotation_euler = [math.radians(a) for a in rot]
        sc.collection.objects.link(s)
    w = bpy.data.worlds.new('w')
    sc.world = w
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (0.55, 0.65, 0.75, 1)
    bg.inputs[1].default_value = 0.7
    sc.view_settings.view_transform = 'Standard'
    px = 300
    sc.render.resolution_x = min(2000, cols * px)
    sc.render.resolution_y = int(sc.render.resolution_x * rows / cols)
    cam.data.ortho_scale = max(cols, rows) * S if cols >= rows else rows * S
    sc.render.filepath = path
    sc.render.image_settings.file_format = 'PNG'
    bpy.ops.render.render(write_still=True)
