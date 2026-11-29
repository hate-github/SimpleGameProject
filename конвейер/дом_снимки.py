# Снимки дома из Blender: спереди, сзади и разрез по подъезду.
# blender -b дом.blend -P дом_снимки.py -- <куда png>
import bpy, sys, os, math
from mathutils import Vector

out = sys.argv[sys.argv.index('--') + 1]
os.makedirs(out, exist_ok=True)
sc = bpy.context.scene
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(55), 0, math.radians(35))
sc.collection.objects.link(sun)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.6, 0.64, 0.68, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x = 960; sc.render.resolution_y = 600
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 28


def снимок(имя, откуда, куда, скрыть=()):
    for o in sc.objects:
        if o.type == 'MESH':
            o.hide_render = any(o.name.startswith(s) for s in скрыть)
    cam.location = Vector(откуда)
    cam.rotation_euler = (Vector(куда) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(out, имя + '.png')
    bpy.ops.render.render(write_still=True)


# Blender: x — вдоль дома, -y — к фасаду (z Godot), z — вверх
снимок('спереди', (14, -30, 9), (0, 0, 6))
снимок('сзади', (-12, 30, 9), (0, 0, 6))
# разрез: без соседних секций и квартир, смотрим в подъезд сбоку
снимок('разрез', (16, -14, 8), (0, 0, 5), скрыть=('секция', 'квартира', 'крыша'))
снимок('подъезд_внутри', (0.6, -0.2, 1.6), (0.6, 5.0, 1.2), скрыть=())
# лестница изнутри: лампа под потолком площадки, взгляд на марш у стены
лампа = bpy.data.objects.new('лампа', bpy.data.lights.new('лампа', 'POINT'))
лампа.data.energy = 300; лампа.location = (0, 2.0, 2.5)
sc.collection.objects.link(лампа)
снимок('лестница', (1.0, 4.6, 1.6), (-0.9, 1.2, 1.5))
лампа.location = (0, 0.0, 3.9)
снимок('марш_сверху', (0.9, -0.2, 3.1), (0.6, 2.6, 2.0))
