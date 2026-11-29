# Дверь квартиры автора (`референсы/модели/Door.fbx`: плита с дерматином
# `Door.jpg` на лице и изнанке) → glb: поворот и масштаб применены, низ
# и середина — в нуле. Размер в игре задаёт код (створка 0.95 × 2.1).
#   blender -b --factory-startup -P дверь_квартиры.py -- <Door.fbx> <куда.glb>
import bpy, sys
from mathutils import Vector

src, dst = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
сетки = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in bpy.context.scene.objects:
    o.select_set(True)
bpy.context.view_layer.objects.active = сетки[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
for o in сетки:
    for v in o.data.vertices:
        lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
for o in сетки:
    for v in o.data.vertices:
        v.co = v.co - Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    o.data.update()
    o.name = 'door_apartment'
print('[дверь] рамка', tuple(round(x, 3) for x in (hi - lo)), [m.name for m in сетки[0].data.materials])
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB', export_image_format='AUTO')
