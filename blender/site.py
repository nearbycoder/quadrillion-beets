"""Renders the beets used on the website.  Run: blender -b -P blender/site.py"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *
import beets
OUT = os.path.join(ROOT, 'site', 'img')
beets.wind = lambda c: 1   # the game keeps wind strength here
reset(); beets.build()
for m in Model.all[:]: m.finish(export=False)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 720; sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
cam.location = (0, -30, 2.4); cam.rotation_euler = (math.radians(85.5), 0, 0)
for r, e in (((45, 0, 35), 4), ((70, 0, -120), 2)):
    s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = e; s.rotation_euler = [math.radians(a) for a in r]; sc.collection.objects.link(s)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.85, .8, .85, 1)
every = {m.name: m for m in Model.all}
print('NAMES', list(every))
for name, out, turn in (('Beet_LOD0', 'beet1', 0), ('Beet_LOD0', 'beet2', 75), ('Beet_LOD0', 'beet3', 190), ('Mandrake', 'mandrake', 8)):
    if name not in every: continue
    for m in every.values():
        for o in m.objs: o.hide_render = m.name != name
    m = every[name]; root = m.objs[0]; root.rotation_euler = (0, 0, math.radians(turn)); bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in m.objs for v in o.data.vertices]
    lo = [min(p[i] for p in pts) for i in range(3)]; hi = [max(p[i] for p in pts) for i in range(3)]
    cam.data.ortho_scale = max(hi[0] - lo[0], hi[2] - lo[2]) * 1.12
    cam.location = ((lo[0] + hi[0]) / 2, -30, (lo[2] + hi[2]) / 2 + 2.36)
    sc.render.filepath = os.path.join(OUT, out + '.png'); bpy.ops.render.render(write_still=True)
