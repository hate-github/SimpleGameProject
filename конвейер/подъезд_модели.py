# Модели подъезда, которых у автора ещё нет (план ночи 30.11.2026, блок 2):
# почтовые ящики и электрощиток. Коробки с накладками — в той же манере, что
# мебель: низкополигонально, текстуры кодом (`текстуры.py`).
#   blender -b --factory-startup -P подъезд_модели.py -- <папка текстур> <куда>
# Оси: Blender Z — вверх, лицо смотрит в −Y (после экспорта — в +Z Godot),
# низ — на нуле, середина — на оси.
import bpy, bmesh, sys, os

текстуры_п, куда = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(куда, exist_ok=True)


def материал(имя, файл, шерох, металл, цвет=None):
    if имя in bpy.data.materials:
        return bpy.data.materials[имя]
    м = bpy.data.materials.new(имя)
    м.use_nodes = True
    bsdf = м.node_tree.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = шерох
    bsdf.inputs['Metallic'].default_value = металл
    if файл:
        tex = м.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(os.path.join(текстуры_п, файл), check_existing=True)
        м.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    else:
        bsdf.inputs['Base Color'].default_value = цвет
    return м


def брус(bm, uvl, мин, макс, слот, плитка=0.5):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']:
        v.co = [(v.co[i] + 0.5) * (макс[i] - мин[i]) + мин[i] for i in range(3)]
    грани = list({f for v in r['verts'] for f in v.link_faces})
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    for f in грани:
        f.material_index = слот
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = l.vert.co
            u, v = {0: (c.y, c.z), 1: (c.x, c.z), 2: (c.x, c.y)}[ax]
            l[uvl].uv = (u / плитка, v / плитка)


def модель(имя, строить, материалы):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new(имя)
    o = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(o)
    for м in материалы():
        o.data.materials.append(м)
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    строить(bm, uvl)
    bm.to_mesh(me)
    bm.free()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, имя + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + '.glb'), export_format='GLB',
                              export_image_format='AUTO')
    print(f'[подъезд] {имя}: граней {len(me.polygons)}')


def ящики(bm, uvl):
    """Ряд почтовых ящиков: корпус 0.8 × 0.6 × 0.2, восемь дверок 2 × 4 со щелями."""
    Ш, В, Г = 0.8, 0.6, 0.2
    брус(bm, uvl, (-Ш / 2, -Г / 2, 0), (Ш / 2, Г / 2, В), 0)
    for ряд in range(2):
        for к in range(4):
            x0 = -Ш / 2 + 0.02 + к * 0.195
            z0 = 0.03 + ряд * 0.29
            брус(bm, uvl, (x0, -Г / 2 - 0.008, z0), (x0 + 0.175, -Г / 2, z0 + 0.26), 0)
            # щель для писем и номерок
            брус(bm, uvl, (x0 + 0.03, -Г / 2 - 0.012, z0 + 0.19), (x0 + 0.145, -Г / 2 - 0.008, z0 + 0.205), 1)
            брус(bm, uvl, (x0 + 0.07, -Г / 2 - 0.011, z0 + 0.03), (x0 + 0.105, -Г / 2 - 0.008, z0 + 0.06), 2)


def щиток(bm, uvl):
    """Электрощиток на этаже: корпус 0.6 × 0.9 × 0.18, дверца с окошком
    для счётчиков, замок."""
    Ш, В, Г = 0.6, 0.9, 0.18
    брус(bm, uvl, (-Ш / 2, -Г / 2, 0), (Ш / 2, Г / 2, В), 0)
    брус(bm, uvl, (-Ш / 2 + 0.02, -Г / 2 - 0.012, 0.02), (Ш / 2 - 0.02, -Г / 2, В - 0.02), 0)
    брус(bm, uvl, (-0.12, -Г / 2 - 0.016, 0.58), (0.12, -Г / 2 - 0.012, 0.74), 1)          # окошко
    брус(bm, uvl, (Ш / 2 - 0.08, -Г / 2 - 0.03, 0.4), (Ш / 2 - 0.05, -Г / 2 - 0.012, 0.47), 2)  # замок


модель('mailboxes', ящики, lambda: [материал('mailbox_paint', 'mailbox_paint.jpg', 0.55, 0.4),
                                   материал('dark', None, 0.6, 0.2, (0.03, 0.03, 0.03, 1)),
                                   материал('brass', None, 0.4, 0.8, (0.55, 0.45, 0.2, 1))])
модель('panel', щиток, lambda: [материал('panel_paint', 'panel_paint.jpg', 0.6, 0.3),
                                материал('dark', None, 0.2, 0.0, (0.05, 0.07, 0.08, 1)),
                                материал('brass', None, 0.4, 0.8, (0.55, 0.45, 0.2, 1))])
