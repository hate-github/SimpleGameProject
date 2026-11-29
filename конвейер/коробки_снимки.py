# Исходные коробки здания как есть (кубами, цвет по группе) — для сверки
# со сплавленным домом теми же камерами, что `дом_снимки.py`.
# blender -b --factory-startup -P коробки_снимки.py -- <локация.tscn> <куда png>
import bpy, sys, os, math, colorsys
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tscn import boxes

tscn, out = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
все, _ = boxes(tscn)
цвета = {}
for b in все:
    g = b['group']
    if g == 'двор':
        continue
    if g not in цвета:
        h = (len(цвета) * 0.137) % 1
        м = bpy.data.materials.new(g)
        м.diffuse_color = (*colorsys.hsv_to_rgb(h, 0.35, 0.85), 1)
        м.use_nodes = True
        м.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = м.diffuse_color
        цвета[g] = м
    x, y, z = b['pos']; sx, sy, sz = b['size']
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, -z, y))
    o = bpy.context.active_object
    o.scale = (sx, sz, sy)
    o.name = b['name']
    o.data.materials.append(цвета[g])
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy = 3.0; sun.rotation_euler = (math.radians(55), 0, math.radians(35))
sc.collection.objects.link(sun)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.6, 0.64, 0.68, 1)
sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x = 960; sc.render.resolution_y = 600
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 28
for имя, откуда, куда in (('спереди', (14, -30, 9), (0, 0, 6)), ('сзади', (-12, 30, 9), (0, 0, 6)),
                           ('сверху', (0, -0.01, 45), (0, 0, 0))):
    cam.location = Vector(откуда)
    cam.rotation_euler = (Vector(куда) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(out, имя + '.png')
    bpy.ops.render.render(write_still=True)
