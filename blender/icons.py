"""Full-colour UI icons rendered from the real models."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *
import beetlib, tools, beets
OUT = os.path.join(ROOT, 'game', 'Assets', 'Resources', 'Icons')
ROT = dict(Pitchfork=(0, 0, -40), Rake=(0, 0, -40), Beacon=(0, 0, -30), Vacuum=(8, 62, 0), Launcher=(8, 62, 0), Hand=(0, 180, 14), Radio=(0, 160, -8), Boomerang=(0, 0, -20))
CROP = dict(Pitchfork=.45, Rake=.45, Beacon=.5, Hand=.62)
reset(); tools.tools(); tools.robots()
sc = None
for m in Model.all[:]: m.finish(export=False)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 192; sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
cam.location = (0, -30, 0); cam.rotation_euler = (math.radians(90), 0, 0)
for r, e in (((45, 0, 30), 4), ((70, 0, -110), 1.6)):
    s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = e; s.rotation_euler = [math.radians(a) for a in r]; sc.collection.objects.link(s)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.8, .85, .9, 1)
allo = [o for m in Model.all for o in m.objs]
for m in Model.all:
    if m.name in ('Drone', 'Plane', 'Grenade', 'Grip'): continue
    for o in allo: o.hide_render = o not in m.objs
    for o in m.objs:
        if o.name.startswith('Propeller'): o.hide_render = True
    rt = ROT.get(m.name, (-12, 28, 0))
    root = m.objs[0]
    R = U2B.to_3x3() @ Euler([math.radians(a) for a in rt], 'YXZ').to_matrix() @ U2B.to_3x3().inverted()
    root.matrix_world = R.to_4x4(); bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in m.objs if not o.hide_render for v in o.data.vertices]
    if m.name in CROP:   # keep the business end
        top = max((R.inverted() @ p).z for p in pts); bot = min((R.inverted() @ p).z for p in pts)
        pts = [p for p in pts if (R.inverted() @ p).z > top - (top - bot) * CROP[m.name]]
    lo = [min(p[i] for p in pts) for i in range(3)]; hi = [max(p[i] for p in pts) for i in range(3)]
    root.location = (-(lo[0] + hi[0]) / 2, 0, -(lo[2] + hi[2]) / 2)
    cam.data.ortho_scale = max(hi[0] - lo[0], hi[2] - lo[2]) * 1.08
    sc.render.filepath = os.path.join(OUT, 't_' + m.name + '.png'); bpy.ops.render.render(write_still=True)
