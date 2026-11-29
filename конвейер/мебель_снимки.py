# Blender без окна: снимок каждой собранной модели с текстурами.
# blender -b --factory-startup -P мебель_снимки.py -- <папка .blend> <куда png>
import bpy, sys, os, math
from mathutils import Vector

src, out = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(out, exist_ok=True)
for f in sorted(os.listdir(src)):
    if not f.endswith('.blend'):
        continue
    bpy.ops.wm.open_mainfile(filepath=os.path.join(src, f))
    sc = bpy.context.scene
    objs = [o for o in sc.objects if o.type == 'MESH']
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    центр = (lo + hi) / 2
    r = (hi - lo).length / 2
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    напр = Vector((1.0, -1.3, 0.7)).normalized()
    cam.location = центр + напр * r * 2.6
    cam.rotation_euler = (центр - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 50
    sc.camera = cam
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    sc.collection.objects.link(sun)
    w = bpy.data.worlds.new('w'); sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.55, 0.58, 0.62, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.8
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x = 480; sc.render.resolution_y = 400
    sc.render.filepath = os.path.join(out, f.replace('.blend', '.png'))
    bpy.ops.render.render(write_still=True)
    print('[снимок]', f)
