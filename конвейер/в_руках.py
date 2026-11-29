# Blender без окна: вещи в руках автора → `модели/в_руках/<Ассет>.glb`.
# blender -b --factory-startup -P в_руках.py -- <папка моделей> <папка текстур> <куда>
#
# Уговор игры (`Дом.Годот/модели/ЧИТАЙ.md`, «Руки и анимации»): хват —
# в начале координат, предмет растёт вверх по +Y, размер настоящий, в метрах
# (вещь в руках игра не масштабирует). Blender — Z вверх; экспорт glTF сам
# переводит Z в Y.
#
# Материал — по высоте грани: ниже `граница` — рукоять, выше — железо.
import bpy, bmesh, sys, os
from mathutils import Vector

арг = sys.argv[sys.argv.index('--') + 1:]
модели_п, текстуры_п, куда = арг[:3]
os.makedirs(куда, exist_ok=True)

# файл автора: (ассет игры, ось длины в файле, граница рукояти (доля длины от низа),
#               рукоять, железо, где хват (доля длины от низа))
ВЕЩИ = [
    ('knife.fbx', 'Knife', 0.455, 'bakelite', 'handle_metal', 0.24),
]
МАТ = {   # файл, метров на плитку, шероховатость, металл
    'bakelite': ('bakelite.jpg', 0.05, 0.4, 0.0),
    'handle_metal': ('handle_metal.jpg', 0.08, 0.35, 0.85),
}


def материал(имя):
    файл, _, шер, мет = МАТ[имя]
    м = bpy.data.materials.new(имя)
    м.use_nodes = True
    п = м.node_tree.nodes['Principled BSDF']
    п.inputs['Roughness'].default_value = шер
    п.inputs['Metallic'].default_value = мет
    т = м.node_tree.nodes.new('ShaderNodeTexImage')
    т.image = bpy.data.images.load(os.path.join(текстуры_п, файл), check_existing=True)
    м.node_tree.links.new(т.outputs['Color'], п.inputs['Base Color'])
    return м


for файл, ассет, граница, рукоять, железо, хват in ВЕЩИ:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(модели_п, файл))
    o = next(o for o in bpy.data.objects if o.type == 'MESH')
    o.data.transform(o.matrix_world)
    o.matrix_world.identity()
    for лишний in [x for x in bpy.data.objects if x != o]:
        bpy.data.objects.remove(лишний)
    vs = [v.co for v in o.data.vertices]
    низ, верх = min(v.z for v in vs), max(v.z for v in vs)
    длина = верх - низ
    # хват — в ноль: по оси — доля длины, поперёк — середина рукояти
    рук = [v for v in vs if v.z < низ + граница * длина]
    cx = (min(v.x for v in рук) + max(v.x for v in рук)) / 2
    cy = (min(v.y for v in рук) + max(v.y for v in рук)) / 2
    сдвиг = Vector((-cx, -cy, -(низ + хват * длина)))
    for v in o.data.vertices:
        v.co += сдвиг
    o.data.materials.clear()
    o.data.materials.append(материал(рукоять))
    o.data.materials.append(материал(железо))
    порог = низ + граница * длина + сдвиг.z
    for f in o.data.polygons:
        f.material_index = 0 if f.center.z < порог else 1
    # развёртка кубом в метрах: плитка текстуры — в масштабе материала
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ось = max(range(3), key=lambda i: abs(n[i]))
        плитка = МАТ[рукоять if f.material_index == 0 else железо][1]
        for l in f.loops:
            c = l.vert.co
            u, w = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ось]
            l[uv].uv = (u / плитка, w / плитка)
    bm.to_mesh(o.data)
    bm.free()
    o.name = ассет
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, ассет + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, ассет + '.glb'), export_format='GLB',
                              export_image_format='JPEG')
    vs = [v.co for v in o.data.vertices]
    print(f'[в руках] {ассет}: длина {длина:.3f} м, от хвата вниз {min(v.z for v in vs):.3f}, '
          f'вверх {max(v.z for v in vs):.3f}, граней {len(o.data.polygons)}')
